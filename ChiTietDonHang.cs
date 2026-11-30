using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MilkSalesSystem.Models
{
    /// <summary>
    /// Thực thể chi tiết đơn hàng, đóng vai trò bảng trung gian liên kết nhiều - nhiều (N - N)
    /// giữa bảng DonHang và bảng SanPham, đồng thời lưu đơn giá tại thời điểm giao dịch.
    /// Ánh xạ trực tiếp tới bảng ChiTietDonHang trong mô hình dữ liệu quan hệ (RDM).
    /// </summary>
    [Table("ChiTietDonHang")]
    public class ChiTietDonHang
    {
        /// <summary>
        /// Khóa chính tự tăng định danh từng dòng chi tiết trong đơn hàng.
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("chi_tiet_id")]
        public int ChiTietId { get; set; }

        /// <summary>
        /// Khóa ngoại tham chiếu tới đơn hàng cha (DonHang.order_id).
        /// </summary>
        [Required(ErrorMessage = "Mã đơn hàng không được để trống.")]
        [Column("order_id")]
        [MaxLength(36)]
        public string OrderId { get; set; } = string.Empty;

        /// <summary>
        /// Khóa ngoại tham chiếu tới sản phẩm sữa được mua (SanPham.product_id).
        /// </summary>
        [Required(ErrorMessage = "Mã sản phẩm không được để trống.")]
        [Column("product_id")]
        [MaxLength(36)]
        public string ProductId { get; set; } = string.Empty;

        /// <summary>
        /// Số lượng sản phẩm mua trên dòng chi tiết này (phải lớn hơn 0).
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Số lượng mua phải ít nhất là 1.")]
        [Column("quantity")]
        public int Quantity { get; set; }

        /// <summary>
        /// Đơn giá chốt tại thời điểm đặt mua (bảo toàn lịch sử giá khi giá danh mục thay đổi sau này).
        /// </summary>
        [Range(0.01, double.MaxValue, ErrorMessage = "Đơn giá tại thời điểm mua phải lớn hơn 0.")]
        [Column("unit_price", TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        /// <summary>
        /// Đối tượng điều hướng tới đơn hàng tương ứng (quan hệ N - 1 với DonHang).
        /// </summary>
        [ForeignKey(nameof(OrderId))]
        public virtual DonHang? DonHang { get; set; }

        /// <summary>
        /// Đối tượng điều hướng tới sản phẩm sữa tương ứng (quan hệ N - 1 với SanPham).
        /// </summary>
        [ForeignKey(nameof(ProductId))]
        public virtual SanPham? SanPham { get; set; }

        /// <summary>
        /// Tính thành tiền cho dòng chi tiết này (Quantity * UnitPrice).
        /// </summary>
        public decimal GetSubtotal()
        {
            if (Quantity <= 0 || UnitPrice <= 0)
            {
                return 0m;
            }

            return Quantity * UnitPrice;
        }

        /// <summary>
        /// Cập nhật số lượng mua mới và kiểm tra tính hợp lệ.
        /// </summary>
        /// <param name="newQuantity">Số lượng mới (phải >= 1).</param>
        public void UpdateQuantity(int newQuantity)
        {
            if (newQuantity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(newQuantity), "Số lượng sản phẩm trong chi tiết đơn hàng phải lớn hơn hoặc bằng 1.");
            }

            Quantity = newQuantity;
        }

        public override string ToString()
        {
            return $"ChiTiet #{ChiTietId} | Đơn: {OrderId} | SP: {ProductId} | SL: {Quantity} | Đơn giá: {UnitPrice:N0} | Thành tiền: {GetSubtotal():N0}";
        }
    }
}
