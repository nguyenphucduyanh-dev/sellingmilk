using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MilkSalesSystem.Models
{
    /// <summary>
    /// Định nghĩa các loại tài khoản người dùng hợp lệ trong hệ thống bán sữa.
    /// Tương ứng với cột user_type trong bảng NguoiDung và phân cấp KháchHàng / QuảnTrịViên.
    /// </summary>
    public static class UserTypes
    {
        public const string KhachHang = "KhachHang";
        public const string QuanTriVien = "QuanTriVien";

        public static readonly string[] All = { KhachHang, QuanTriVien };

        public static bool IsValid(string? userType)
        {
            if (string.IsNullOrWhiteSpace(userType))
            {
                return false;
            }

            return string.Equals(userType, KhachHang, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(userType, QuanTriVien, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// Thực thể đại diện cho người dùng trong hệ thống (bao gồm Khách hàng và Quản trị viên).
    /// Ánh xạ trực tiếp tới bảng NguoiDung trong mô hình dữ liệu quan hệ (RDM).
    /// </summary>
    [Table("NguoiDung")]
    public class NguoiDung
    {
        /// <summary>
        /// Khóa chính định danh duy nhất cho từng người dùng.
        /// </summary>
        [Key]
        [Column("user_id")]
        [MaxLength(36)]
        public string UserId { get; set; } = string.Empty;

        /// <summary>
        /// Họ và tên đầy đủ của người dùng.
        /// </summary>
        [Required(ErrorMessage = "Họ và tên không được để trống.")]
        [Column("name")]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Địa chỉ email duy nhất dùng để đăng nhập và nhận thông báo hệ thống.
        /// </summary>
        [Required(ErrorMessage = "Email không được để trống.")]
        [EmailAddress(ErrorMessage = "Định dạng email không hợp lệ.")]
        [Column("email")]
        [MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Mật khẩu tài khoản (cần lưu dưới dạng chuỗi đã băm an toàn ở tầng Service/Auth).
        /// </summary>
        [Required(ErrorMessage = "Mật khẩu không được để trống.")]
        [Column("password")]
        [MaxLength(255)]
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Địa chỉ liên hệ hoặc địa chỉ nhận hàng mặc định của người dùng.
        /// </summary>
        [Column("address")]
        [MaxLength(255)]
        public string Address { get; set; } = string.Empty;

        /// <summary>
        /// Số điện thoại liên lạc của người dùng.
        /// </summary>
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
        [Column("phone_number")]
        [MaxLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>
        /// Loại tài khoản/vai trò người dùng: "KhachHang" hoặc "QuanTriVien".
        /// </summary>
        [Required]
        [Column("user_type")]
        [MaxLength(30)]
        public string UserType { get; set; } = UserTypes.KhachHang;

        /// <summary>
        /// Danh sách các đơn hàng thuộc về người dùng này (quan hệ 1 - N với DonHang).
        /// </summary>
        public virtual ICollection<DonHang> DonHangs { get; set; } = new List<DonHang>();

        /// <summary>
        /// Kiểm tra xem tài khoản hiện tại có phải là Quản trị viên hay không.
        /// </summary>
        public bool IsAdmin()
        {
            return string.Equals(UserType, UserTypes.QuanTriVien, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Kiểm tra xem tài khoản hiện tại có phải là Khách hàng hay không.
        /// </summary>
        public bool IsCustomer()
        {
            return string.Equals(UserType, UserTypes.KhachHang, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Cập nhật thông tin hồ sơ cá nhân (họ tên, số điện thoại, địa chỉ).
        /// </summary>
        /// <param name="newName">Họ tên mới.</param>
        /// <param name="newPhoneNumber">Số điện thoại mới.</param>
        /// <param name="newAddress">Địa chỉ mới.</param>
        public void UpdateProfile(string newName, string newPhoneNumber, string newAddress)
        {
            if (!string.IsNullOrWhiteSpace(newName))
            {
                Name = newName.Trim();
            }

            if (!string.IsNullOrWhiteSpace(newPhoneNumber))
            {
                PhoneNumber = newPhoneNumber.Trim();
            }

            if (newAddress != null)
            {
                Address = newAddress.Trim();
            }
        }

        /// <summary>
        /// Trả về chuỗi mô tả ngắn gọn thông tin người dùng phục vụ ghi log hoặc hiển thị.
        /// </summary>
        public override string ToString()
        {
            return $"[{UserType}] {Name} ({Email}) - ID: {UserId}";
        }
    }
}
