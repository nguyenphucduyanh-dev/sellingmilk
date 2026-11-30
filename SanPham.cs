using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MilkSalesSystem.Models
{
    /// <summary>
    /// Tập hợp các hằng số phân loại nhóm sản phẩm sữa theo mô hình lớp và RDM.
    /// </summary>
    public static class ProductTypes
    {
        public const string MilkPowder = "MilkPowder";       // Sữa bột
        public const string LiquidMilk = "LiquidMilk";       // Sữa nước / sữa tươi
        public const string DairyProduct = "DairyProduct";   // Các chế phẩm từ sữa khác

        public static readonly string[] All = { MilkPowder, LiquidMilk, DairyProduct };

        public static bool IsValid(string? productType)
        {
            if (string.IsNullOrWhiteSpace(productType))
            {
                return false;
            }

            return string.Equals(productType, MilkPowder, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(productType, LiquidMilk, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(productType, DairyProduct, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// Thực thể đại diện cho một sản phẩm sữa trong danh mục cửa hàng.
    /// Ánh xạ trực tiếp tới bảng SanPham trong mô hình dữ liệu quan hệ (RDM).
    /// </summary>
    [Table("SanPham")]
    public class SanPham
    {
        /// <summary>
        /// Khóa chính định danh sản phẩm sữa.
        /// </summary>
        [Key]
        [Column("product_id")]
        [MaxLength(36)]
        public string ProductId { get; set; } = string.Empty;

        /// <summary>
        /// Tên sản phẩm sữa.
        /// </summary>
        [Required(ErrorMessage = "Tên sản phẩm không được để trống.")]
        [Column("name")]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Thương hiệu sản xuất (ví dụ: Vinamilk, TH True Milk, Abbott...).
        /// </summary>
        [Required(ErrorMessage = "Thương hiệu không được để trống.")]
        [Column("brand")]
        [MaxLength(100)]
        public string Brand { get; set; } = string.Empty;

        /// <summary>
        /// Mô tả chi tiết về sản phẩm, công dụng và hướng dẫn sử dụng.
        /// </summary>
        [Column("description", TypeName = "TEXT")]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Đơn giá bán hiện hành của sản phẩm (phải lớn hơn 0).
        /// </summary>
        [Range(0.01, double.MaxValue, ErrorMessage = "Đơn giá sản phẩm phải lớn hơn 0.")]
        [Column("unit_price", TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        /// <summary>
        /// Số lượng tồn kho hiện có của sản phẩm (không được âm).
        /// </summary>
        [Range(0, int.MaxValue, ErrorMessage = "Số lượng tồn kho không được nhỏ hơn 0.")]
        [Column("in_stock_quantity")]
        public int InStockQuantity { get; set; }

        /// <summary>
        /// Thông tin thành phần và giá trị dinh dưỡng của sản phẩm.
        /// </summary>
        [Column("nutrition", TypeName = "TEXT")]
        public string Nutrition { get; set; } = string.Empty;

        /// <summary>
        /// Thể tích hoặc khối lượng tịnh (ví dụ: 180ml, 1L, 800g).
        /// </summary>
        [Column("volume")]
        [MaxLength(50)]
        public string Volume { get; set; } = string.Empty;

        /// <summary>
        /// Độ tuổi phù hợp sử dụng sản phẩm (ví dụ: 0-12 tháng, 1-3 tuổi, mọi lứa tuổi).
        /// </summary>
        [Column("age_suitable")]
        [MaxLength(100)]
        public string AgeSuitable { get; set; } = string.Empty;

        /// <summary>
        /// Loại sản phẩm: "MilkPowder", "LiquidMilk" hoặc "DairyProduct".
        /// </summary>
        [Required(ErrorMessage = "Loại sản phẩm không được để trống.")]
        [Column("product_type")]
        [MaxLength(30)]
        public string ProductType { get; set; } = ProductTypes.LiquidMilk;

        /// <summary>
        /// Danh sách các dòng chi tiết đơn hàng tham chiếu tới sản phẩm này (quan hệ 1 - N).
        /// </summary>
        public virtual ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();

        /// <summary>
        /// Kiểm tra xem sản phẩm hiện còn hàng trong kho hay không.
        /// </summary>
        public bool IsInStock(int requestedQuantity = 1)
        {
            return requestedQuantity > 0 && InStockQuantity >= requestedQuantity;
        }

        /// <summary>
        /// Cập nhật số lượng tồn kho theo mức chênh lệch (dương để nhập/hoàn kho, âm để xuất bán).
        /// Ném ngoại lệ nếu tồn kho sau cập nhật bị âm.
        /// </summary>
        /// <param name="deltaQuantity">Số lượng thay đổi.</param>
        public void AdjustStock(int deltaQuantity)
        {
            int updatedQuantity = InStockQuantity + deltaQuantity;
            if (updatedQuantity < 0)
            {
                throw new InvalidOperationException(
                    $"Không đủ tồn kho cho sản phẩm '{Name}' (Hiện có: {InStockQuantity}, yêu cầu giảm: {Math.Abs(deltaQuantity)}).");
            }

            InStockQuantity = updatedQuantity;
        }

        /// <summary>
        /// Cập nhật thông tin chi tiết của sản phẩm sau khi kiểm tra hợp lệ giá và tồn kho.
        /// </summary>
        public void UpdateDetails(
            string name,
            string brand,
            string description,
            decimal unitPrice,
            int inStockQuantity,
            string nutrition,
            string volume,
            string ageSuitable,
            string productType)
        {
            if (unitPrice <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(unitPrice), "Đơn giá phải lớn hơn 0.");
            }

            if (inStockQuantity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(inStockQuantity), "Số lượng tồn kho không được âm.");
            }

            if (!ProductTypes.IsValid(productType))
            {
                throw new ArgumentException("Loại sản phẩm không hợp lệ.", nameof(productType));
            }

            Name = name.Trim();
            Brand = brand.Trim();
            Description = description?.Trim() ?? string.Empty;
            UnitPrice = unitPrice;
            InStockQuantity = inStockQuantity;
            Nutrition = nutrition?.Trim() ?? string.Empty;
            Volume = volume?.Trim() ?? string.Empty;
            AgeSuitable = ageSuitable?.Trim() ?? string.Empty;
            ProductType = productType;
        }

        public override string ToString()
        {
            return $"[{ProductType}] {Name} - {Brand} | Giá: {UnitPrice:N0} | Tồn kho: {InStockQuantity}";
        }
    }
}
