using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using MilkSalesSystem.Models;
using MilkSalesSystem.Repositories;

namespace MilkSalesSystem.Services
{
    /// <summary>
    /// Kết quả trả về cho nghiệp vụ đăng ký hoặc đăng nhập.
    /// </summary>
    public class AuthResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? Token { get; set; }
        public NguoiDung? User { get; set; }
    }

    /// <summary>
    /// Giao diện dịch vụ xác thực và quản lý JWT Token.
    /// Ánh xạ từ lớp AuthService trong Sơ đồ lớp (Class Diagram).
    /// </summary>
    public interface IAuthService
    {
        Task<AuthResult> RegisterCustomerAsync(
            string name,
            string email,
            string password,
            string phoneNumber,
            string address);

        Task<AuthResult> AuthenticateUserAsync(string email, string password);
        bool VerifyLogin(string? token);
        ClaimsPrincipal? VerifyJWTToken(string token);
        string GenerateJWTToken(NguoiDung user);
    }

    /// <summary>
    /// Lớp triển khai nghiệp vụ đăng ký tài khoản, xác thực đăng nhập, băm mật khẩu và cấp/kiểm tra JWT Token.
    /// </summary>
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IConfiguration _configuration;

        public AuthService(IUserRepository userRepository, IConfiguration configuration)
        {
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        }

        /// <summary>
        /// Đăng ký tài khoản Khách hàng mới (tương ứng phương thức registerCustomer(data)).
        /// Kiểm tra định dạng email, độ mạnh mật khẩu, trùng lặp email và mã hóa mật khẩu trước khi lưu.
        /// </summary>
        public async Task<AuthResult> RegisterCustomerAsync(
            string name,
            string email,
            string password,
            string phoneNumber,
            string address)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return new AuthResult { Success = false, Message = "Họ và tên không được để trống." };
            }

            if (string.IsNullOrWhiteSpace(email) || !IsValidEmailFormat(email))
            {
                return new AuthResult { Success = false, Message = "Địa chỉ email không hợp lệ." };
            }

            if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            {
                return new AuthResult { Success = false, Message = "Mật khẩu phải có ít nhất 6 ký tự." };
            }

            if (!string.IsNullOrWhiteSpace(phoneNumber) && !IsValidVietnamesePhone(phoneNumber))
            {
                return new AuthResult { Success = false, Message = "Số điện thoại không đúng định dạng (10-11 chữ số)." };
            }

            // Kiểm tra ngoại lệ trùng Email trong CSDL
            bool emailExists = await _userRepository.ExistsByEmailAsync(email);
            if (emailExists)
            {
                return new AuthResult
                {
                    Success = false,
                    Message = $"Email '{email.Trim()}' đã được sử dụng. Vui lòng chọn email khác."
                };
            }

            var newCustomer = new NguoiDung
            {
                UserId = $"USR-{Guid.NewGuid().ToString("N")[..8].ToUpper()}",
                Name = name.Trim(),
                Email = email.Trim().ToLower(),
                Password = HashPassword(password),
                PhoneNumber = phoneNumber?.Trim() ?? string.Empty,
                Address = address?.Trim() ?? string.Empty,
                UserType = UserTypes.KhachHang
            };

            var createdUser = await _userRepository.AddAsync(newCustomer);
            string token = GenerateJWTToken(createdUser);

            return new AuthResult
            {
                Success = true,
                Message = "Đăng ký tài khoản khách hàng thành công.",
                Token = token,
                User = createdUser
            };
        }

        /// <summary>
        /// Xác thực thông tin đăng nhập (tương ứng phương thức authenticateUser(credentials)).
        /// </summary>
        public async Task<AuthResult> AuthenticateUserAsync(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                return new AuthResult
                {
                    Success = false,
                    Message = "Vui lòng nhập đầy đủ email và mật khẩu."
                };
            }

            var user = await _userRepository.GetByEmailAsync(email);
            if (user == null)
            {
                return new AuthResult
                {
                    Success = false,
                    Message = "Tài khoản không tồn tại hoặc sai thông tin đăng nhập."
                };
            }

            string hashedInput = HashPassword(password);
            if (!string.Equals(user.Password, hashedInput, StringComparison.Ordinal))
            {
                return new AuthResult
                {
                    Success = false,
                    Message = "Mật khẩu không chính xác."
                };
            }

            // Cấp JWT Token sau khi xác thực thành công
            string jwtToken = GenerateJWTToken(user);

            return new AuthResult
            {
                Success = true,
                Message = "Đăng nhập thành công.",
                Token = jwtToken,
                User = user
            };
        }

        /// <summary>
        /// Kiểm tra trạng thái phiên đăng nhập hiện tại thông qua JWT Token (tương ứng verifyLogin()).
        /// </summary>
        public bool VerifyLogin(string? token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return false;
            }

            var principal = VerifyJWTToken(token);
            return principal != null && principal.Identity?.IsAuthenticated == true;
        }

        /// <summary>
        /// Giải mã và kiểm tra tính hợp lệ của JWT Token (tương ứng verifyJWTToken()).
        /// </summary>
        public ClaimsPrincipal? VerifyJWTToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            try
            {
                string secretKey = GetJwtSecretKey();
                var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
                var tokenHandler = new JwtSecurityTokenHandler();

                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = key,
                    ValidateIssuer = true,
                    ValidIssuer = _configuration["Jwt:Issuer"] ?? "MilkSalesSystem",
                    ValidateAudience = true,
                    ValidAudience = _configuration["Jwt:Audience"] ?? "MilkSalesSystemUsers",
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };

                return tokenHandler.ValidateToken(token, validationParameters, out _);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Sinh chuỗi JWT Token chứa thông tin định danh và phân quyền của người dùng (tương ứng generateJWTToken()).
        /// </summary>
        public string GenerateJWTToken(NguoiDung user)
        {
            if (user == null)
            {
                throw new ArgumentNullException(nameof(user));
            }

            string secretKey = GetJwtSecretKey();
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.UserId),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(ClaimTypes.NameIdentifier, user.UserId),
                new Claim(ClaimTypes.Name, user.Name),
                new Claim(ClaimTypes.Role, user.UserType),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            int expireMinutes = int.TryParse(_configuration["Jwt:ExpireMinutes"], out int mins) ? mins : 120;

            var tokenDescriptor = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"] ?? "MilkSalesSystem",
                audience: _configuration["Jwt:Audience"] ?? "MilkSalesSystemUsers",
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(expireMinutes),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
        }

        // =========================================================================
        // CÁC PHƯƠNG THỨC HỖ TRỢ NỘI BỘ (BĂM MẬT KHẨU & KIỂM TRA ĐỊNH DẠNG)
        // =========================================================================

        private string GetJwtSecretKey()
        {
            return _configuration["Jwt:Key"]
                   ?? "MilkSalesSystem_SuperSecretKey_ForJWT_Authentication_2026!";
        }

        private static string HashPassword(string plainPassword)
        {
            using var sha256 = SHA256.Create();
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(plainPassword));
            var builder = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes)
            {
                builder.Append(b.ToString("x2"));
            }
            return builder.ToString();
        }

        private static bool IsValidEmailFormat(string email)
        {
            return Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }

        private static bool IsValidVietnamesePhone(string phone)
        {
            return Regex.IsMatch(phone.Trim(), @"^(0|\+84)[0-9]{9,10}$");
        }
    }
}
