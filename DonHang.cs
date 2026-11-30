using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;

namespace MilkSalesSystem.Models
{
    /// <summary>
    /// Các trạng thái vòng đời chuẩn của một đơn hàng trong hệ thống bán sữa.
    /// </summary>
    public static class OrderStatuses
    {
        public const string Pending = "DangXuLy";         // Đang xử lý
        public const string Shipping = "DangGiao";        // Đang giao hàng
        public const string Completed = "DaHoanThanh";    // Đã hoàn thành
        public const string Cancelled = "DaHuy";          // Đã hủy

        public static readonly string[] All = { Pending, Shipping, Completed, Cancelled };
    }

    /// <summary>
    /// Thực thể đại diện cho đơn đặt hàng của khách hàng.
    /// Ánh xạ trực tiếp tới bảng DonHang trong mô hình dữ liệu quan hệ (RDM).
    /// </summary>
    [Table("DonHang")]
    public class DonHang
    {
        /// <summary>
        /// Khóa chính định danh đơn hàng.
        /// </summary>
        [Key]
        [Column("order_id")]
        [MaxLength(36)]
        public string OrderId { get; set; } = string.Empty;

        /// <summary>
        /// Khóa ngoại liên kết tới người dùng (Khách hàng) đã tạo đơn hàng.
        /// </summary>
        [Required(ErrorMessage = "Mã người dùng đặt hàng không được để trống.")]
        [Column("user_id")]
        [MaxLength(36)]
        public string UserId { get; set; } = string.Empty;

        /// <summary>
        /// Thời điểm khách hàng đặt đơn hàng.
        /// </summary>
        [Column("order_date")]
        public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Tổng giá trị thanh toán của đơn hàng.
        /// </summary>
        [Range(0, double.MaxValue, ErrorMessage = "Tổng giá trị đơn hàng không được âm.")]
        [Column("total_amount", TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        /// <summary>
        /// Trạng thái hiện tại của đơn hàng.
        /// </summary>
        [Required]
        [Column("status")]
        [MaxLength(30)]
        public string Status { get; set; } = OrderStatuses.Pending;

        /// <summary>
        /// Đối tượng điều hướng tới khách hàng sở hữu đơn hàng (quan hệ N - 1).
        /// </summary>
        [ForeignKey(nameof(UserId))]
        public virtual NguoiDung? NguoiDung { get; set; }

        /// <summary>
        /// Danh sách các dòng chi tiết sản phẩm thuộc đơn hàng này (quan hệ 1 - N).
        /// </summary>
        public virtual ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();

        /// <summary>
        /// Tính lại và cập nhật TotalAmount dựa trên tổng thành tiền của toàn bộ ChiTietDonHang.
        /// </summary>
        public decimal RecalculateTotalAmount()
        {
            TotalAmount = ChiTietDonHangs?.Sum(item => item.GetSubtotal()) ?? 0m;
            return TotalAmount;
        }

        /// <summary>
        /// Cập nhật trạng thái đơn hàng sau khi kiểm tra tính hợp lệ của trạng thái mới.
        /// </summary>
        /// <param name="newStatus">Trạng thái mới của đơn hàng.</param>
        public void UpdateStatus(string newStatus)
        {
            if (!OrderStatuses.All.Contains(newStatus))
            {
                throw new ArgumentException($"Trạng thái đơn hàng '{newStatus}' không hợp lệ.", nameof(newStatus));
            }

            if (string.Equals(Status, OrderStatuses.Cancelled, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Không thể thay đổi trạng thái của đơn hàng đã bị hủy.");
            }

            Status = newStatus;
        }

        public override string ToString()
        {
            return $"Đơn hàng #{OrderId} | KH: {UserId} | Ngày: {OrderDate:yyyy-MM-dd HH:mm} | Tổng tiền: {TotalAmount:N0} | Trạng thái: {Status}";
        }
    }
}
