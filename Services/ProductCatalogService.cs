using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MilkSalesSystem.Models;
using MilkSalesSystem.Repositories;

namespace MilkSalesSystem.Services
{
    /// <summary>
    /// Kết quả thao tác nghiệp vụ trên danh mục sản phẩm sữa.
    /// </summary>
    public class ProductOperationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public SanPham? Product { get; set; }
    }

    /// <summary>
    /// Giao diện dịch vụ quản lý và khai thác danh mục sản phẩm sữa.
    /// Ánh xạ từ lớp ProductCatalogManager trong Sơ đồ lớp (Class Diagram).
    /// </summary>
    public interface IProductCatalogService
    {
        Task<IEnumerable<SanPham>> ViewProductListAsync();
        Task<SanPham?> ViewProductDetailsAsync(string productId);
        Task<IEnumerable<SanPham>> SearchProductsAsync(string? keyword);
        Task<IEnumerable<SanPham>> FilterProductsAsync(
            string? keyword = null,
            string? brand = null,
            string? productType = null,
            string? ageSuitable = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            bool onlyInStock = false);

        Task<ProductOperationResult> AddProductAsync(SanPham newProduct);
        Task<ProductOperationResult> UpdateProductDetailsAsync(string productId, SanPham updatedData);
        Task<ProductOperationResult> UpdateProductStockAsync(string productId, int deltaQuantity);
        Task<ProductOperationResult> RemoveProductAsync(string productId);
    }

    /// <summary>
    /// Lớp triển khai toàn bộ nghiệp vụ Xem, Tìm kiếm, Lọc và Thêm/Sửa/Xóa sản phẩm sữa.
    /// </summary>
    public class ProductCatalogService : IProductCatalogService
    {
        private readonly IProductRepository _productRepository;

        public ProductCatalogService(IProductRepository productRepository)
        {
            _productRepository = productRepository ?? throw new ArgumentNullException(nameof(productRepository));
        }

        /// <summary>
        /// Lấy danh sách tất cả sản phẩm sữa (tương ứng viewProductList()).
        /// </summary>
        public async Task<IEnumerable<SanPham>> ViewProductListAsync()
        {
            return await _productRepository.GetAllAsync();
        }

        /// <summary>
        /// Xem chi tiết một sản phẩm theo mã product_id (tương ứng viewProductDetails()).
        /// </summary>
        public async Task<SanPham?> ViewProductDetailsAsync(string productId)
        {
            if (string.IsNullOrWhiteSpace(productId))
            {
                return null;
            }

            return await _productRepository.GetByIdAsync(productId);
        }

        /// <summary>
        /// Tìm kiếm sản phẩm theo từ khóa (tương ứng Use Case Tìm kiếm sản phẩm).
        /// </summary>
        public async Task<IEnumerable<SanPham>> SearchProductsAsync(string? keyword)
        {
            return await _productRepository.SearchByKeywordAsync(keyword);
        }

        /// <summary>
        /// Lọc danh sách sản phẩm theo nhiều tiêu chí (tương ứng filterProducts()).
        /// </summary>
        public async Task<IEnumerable<SanPham>> FilterProductsAsync(
            string? keyword = null,
            string? brand = null,
            string? productType = null,
            string? ageSuitable = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            bool onlyInStock = false)
        {
            if (minPrice.HasValue && maxPrice.HasValue && minPrice.Value > maxPrice.Value)
            {
                throw new ArgumentException("Giá tối thiểu không được lớn hơn giá tối đa.");
            }

            return await _productRepository.FilterAsync(
                keyword, brand, productType, ageSuitable, minPrice, maxPrice, onlyInStock);
        }

        /// <summary>
        /// Thêm mới một sản phẩm sữa vào danh mục (tương ứng addProduct()).
        /// Kiểm tra chặt chẽ các ràng buộc nghiệp vụ: tên, thương hiệu, giá > 0, tồn kho >= 0 và loại sản phẩm hợp lệ.
        /// </summary>
        public async Task<ProductOperationResult> AddProductAsync(SanPham newProduct)
        {
            if (newProduct == null)
            {
                return new ProductOperationResult { Success = false, Message = "Dữ liệu sản phẩm không được rỗng." };
            }

            string? validationError = ValidateProductData(newProduct);
            if (validationError != null)
            {
                return new ProductOperationResult { Success = false, Message = validationError };
            }

            newProduct.ProductId = string.IsNullOrWhiteSpace(newProduct.ProductId)
                ? $"PRD-{Guid.NewGuid().ToString("N")[..8].ToUpper()}"
                : newProduct.ProductId.Trim();

            newProduct.Name = newProduct.Name.Trim();
            newProduct.Brand = newProduct.Brand.Trim();
            newProduct.Description = newProduct.Description?.Trim() ?? string.Empty;
            newProduct.Nutrition = newProduct.Nutrition?.Trim() ?? string.Empty;
            newProduct.Volume = newProduct.Volume?.Trim() ?? string.Empty;
            newProduct.AgeSuitable = newProduct.AgeSuitable?.Trim() ?? string.Empty;

            var created = await _productRepository.AddAsync(newProduct);
            return new ProductOperationResult
            {
                Success = true,
                Message = $"Đã thêm sản phẩm '{created.Name}' vào danh mục thành công.",
                Product = created
            };
        }

        /// <summary>
        /// Cập nhật thông tin chi tiết sản phẩm hiện có (tương ứng updateProductDetails() & updateProductCatalog()).
        /// </summary>
        public async Task<ProductOperationResult> UpdateProductDetailsAsync(string productId, SanPham updatedData)
        {
            if (string.IsNullOrWhiteSpace(productId))
            {
                return new ProductOperationResult { Success = false, Message = "Mã sản phẩm không hợp lệ." };
            }

            var existingProduct = await _productRepository.GetByIdAsync(productId);
            if (existingProduct == null)
            {
                return new ProductOperationResult
                {
                    Success = false,
                    Message = $"Không tìm thấy sản phẩm có mã '{productId}'."
                };
            }

            string? validationError = ValidateProductData(updatedData);
            if (validationError != null)
            {
                return new ProductOperationResult { Success = false, Message = validationError };
            }

            existingProduct.UpdateDetails(
                updatedData.Name,
                updatedData.Brand,
                updatedData.Description,
                updatedData.UnitPrice,
                updatedData.InStockQuantity,
                updatedData.Nutrition,
                updatedData.Volume,
                updatedData.AgeSuitable,
                updatedData.ProductType);

            var saved = await _productRepository.UpdateAsync(existingProduct);
            return new ProductOperationResult
            {
                Success = true,
                Message = $"Đã cập nhật thông tin sản phẩm '{saved.Name}' thành công.",
                Product = saved
            };
        }

        /// <summary>
        /// Cập nhật số lượng tồn kho của sản phẩm (nhập thêm hoặc điều chỉnh kho).
        /// </summary>
        public async Task<ProductOperationResult> UpdateProductStockAsync(string productId, int deltaQuantity)
        {
            var existingProduct = await _productRepository.GetByIdAsync(productId);
            if (existingProduct == null)
            {
                return new ProductOperationResult { Success = false, Message = "Không tìm thấy sản phẩm." };
            }

            try
            {
                existingProduct.AdjustStock(deltaQuantity);
                var updated = await _productRepository.UpdateAsync(existingProduct);
                return new ProductOperationResult
                {
                    Success = true,
                    Message = $"Đã cập nhật tồn kho của '{updated.Name}' thành {updated.InStockQuantity}.",
                    Product = updated
                };
            }
            catch (InvalidOperationException ex)
            {
                return new ProductOperationResult { Success = false, Message = ex.Message };
            }
        }

        /// <summary>
        /// Xóa sản phẩm khỏi danh mục (tương ứng removeProduct()).
        /// Nếu sản phẩm đã có trong lịch sử ChiTietDonHang thì chặn xóa cứng để đảm bảo toàn vẹn RDM.
        /// </summary>
        public async Task<ProductOperationResult> RemoveProductAsync(string productId)
        {
            if (string.IsNullOrWhiteSpace(productId))
            {
                return new ProductOperationResult { Success = false, Message = "Mã sản phẩm không hợp lệ." };
            }

            var existingProduct = await _productRepository.GetByIdAsync(productId);
            if (existingProduct == null)
            {
                return new ProductOperationResult
                {
                    Success = false,
                    Message = $"Không tìm thấy sản phẩm có mã '{productId}'."
                };
            }

            // Kiểm tra ngoại lệ ràng buộc khóa ngoại với ChiTietDonHang
            bool hasOrders = await _productRepository.HasOrderReferencesAsync(productId);
            if (hasOrders)
            {
                // Chuyển tồn kho về 0 thay vì xóa cứng để bảo toàn lịch sử đơn hàng của khách
                existingProduct.InStockQuantity = 0;
                await _productRepository.UpdateAsync(existingProduct);

                return new ProductOperationResult
                {
                    Success = false,
                    Message = $"Sản phẩm '{existingProduct.Name}' đã phát sinh đơn hàng nên không thể xóa vĩnh viễn. Hệ thống đã đặt tồn kho về 0 (ngừng kinh doanh).",
                    Product = existingProduct
                };
            }

            bool deleted = await _productRepository.DeleteAsync(productId);
            return new ProductOperationResult
            {
                Success = deleted,
                Message = deleted
                    ? $"Đã xóa sản phẩm '{existingProduct.Name}' khỏi hệ thống."
                    : "Xóa sản phẩm thất bại."
            };
        }

        /// <summary>
        /// Kiểm tra tính hợp lệ của dữ liệu sản phẩm sữa trước khi lưu.
        /// </summary>
        private static string? ValidateProductData(SanPham product)
        {
            if (string.IsNullOrWhiteSpace(product.Name))
            {
                return "Tên sản phẩm sữa không được để trống.";
            }

            if (string.IsNullOrWhiteSpace(product.Brand))
            {
                return "Thương hiệu sản phẩm không được để trống.";
            }

            if (product.UnitPrice <= 0)
            {
                return "Đơn giá sản phẩm phải lớn hơn 0.";
            }

            if (product.InStockQuantity < 0)
            {
                return "Số lượng tồn kho không được nhỏ hơn 0.";
            }

            if (!ProductTypes.IsValid(product.ProductType))
            {
                return $"Loại sản phẩm không hợp lệ. Chỉ chấp nhận: {string.Join(", ", ProductTypes.All)}.";
            }

            return null;
        }
    }
}
