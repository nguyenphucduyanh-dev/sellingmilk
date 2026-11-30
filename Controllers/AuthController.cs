using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MilkSalesSystem.Services;

namespace MilkSalesSystem.Controllers
{
    /// <summary>
    /// DTO tiếp nhận dữ liệu đăng ký tài khoản khách hàng từ giao diện HTML.
    /// </summary>
    public class RegisterRequestDto
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO tiếp nhận thông tin đăng nhập từ giao diện HTML.
    /// </summary>
    public class LoginRequestDto
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// Controller xử lý các yêu cầu xác thực: Đăng ký tài khoản, Đăng nhập và Kiểm tra phiên JWT.
    /// Tương ứng Use Case Đăng ký tài khoản & Use Case Đăng nhập.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        }

        /// <summary>
        /// API Đăng ký tài khoản khách hàng mới.
        /// POST: /api/auth/register
        /// </summary>
        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDto request)
        {
            if (request == null)
            {
                return BadRequest(new { success = false, message = "Dữ liệu đăng ký không hợp lệ." });
            }

            var result = await _authService.RegisterCustomerAsync(
                request.Name,
                request.Email,
                request.Password,
                request.PhoneNumber,
                request.Address);

            if (!result.Success)
            {
                return BadRequest(new
                {
                    success = false,
                    message = result.Message
                });
            }

            return Created(string.Empty, new
            {
                success = true,
                message = result.Message,
                token = result.Token,
                user = new
                {
                    userId = result.User!.UserId,
                    name = result.User.Name,
                    email = result.User.Email,
                    phoneNumber = result.User.PhoneNumber,
                    address = result.User.Address,
                    userType = result.User.UserType
                }
            });
        }

        /// <summary>
        /// API Đăng nhập hệ thống và cấp phát JWT Token.
        /// POST: /api/auth/login
        /// </summary>
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
        {
            if (request == null)
            {
                return BadRequest(new { success = false, message = "Dữ liệu đăng nhập không hợp lệ." });
            }

            var result = await _authService.AuthenticateUserAsync(request.Email, request.Password);
            if (!result.Success)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = result.Message
                });
            }

            return Ok(new
            {
                success = true,
                message = result.Message,
                token = result.Token,
                user = new
                {
                    userId = result.User!.UserId,
                    name = result.User.Name,
                    email = result.User.Email,
                    userType = result.User.UserType
                }
            });
        }

        /// <summary>
        /// API Kiểm tra tính hợp lệ của phiên đăng nhập hiện tại từ JWT Token.
        /// GET: /api/auth/verify
        /// </summary>
        [HttpGet("verify")]
        [Authorize]
        public IActionResult VerifySession()
        {
            string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            string? name = User.FindFirstValue(ClaimTypes.Name);
            string? email = User.FindFirstValue(ClaimTypes.Email);
            string? role = User.FindFirstValue(ClaimTypes.Role);

            return Ok(new
            {
                success = true,
                message = "Phiên đăng nhập hợp lệ.",
                user = new
                {
                    userId,
                    name,
                    email,
                    userType = role
                }
            });
        }
    }
}
