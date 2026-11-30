using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MilkSalesSystem.Data;
using MilkSalesSystem.Models;

namespace MilkSalesSystem.Repositories
{
    /// <summary>
    /// Giao diện định nghĩa các thao tác truy xuất dữ liệu cho thực thể SanPham.
    /// Ánh xạ từ lớp ProductRepository trong Sơ đồ lớp (Class Diagram).
    /// </summary>
    public interface IProductRepository
    {
        Task<IEnumerable<SanPham>> GetAllAsync();
        Task<SanPham?> GetByIdAsync(string productId);
        Task<IEnumerable<SanPham>> SearchByKeywordAsync(string? keyword);
        Task<IEnumerable<SanPham>> FilterAsync(
            string? keyword = null,
            string? brand = null,
            string? productType = null,
            string? ageSuitable = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            bool onlyInStock = false);
        Task<bool> HasOrderReferencesAsync(string productId);
        Task<SanPham> AddAsync(SanPham product);
        Task<SanPham> UpdateAsync(SanPham product);
        Task<bool> DeleteAsync(string productId);
    }

    /// <summary>
    /// Lớp triển khai truy xuất, tìm kiếm, lọc và cập nhật dữ liệu bảng SanPham.
    /// </summary>
    public class ProductRepository : IProductRepository
    {
        private readonly MilkStoreDbContext _context;

        public ProductRepository(MilkStoreDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <summary>
        /// Lấy danh sách tất cả sản phẩm sữa hiện có trong danh mục.
        /// </summary>
        public async Task<IEnumerable<SanPham>> GetAllAsync()
        {
            return await _context.SanPhams
                .AsNoTracking()
                .OrderBy(p => p.Name)
                .ToListAsync();
        }

        /// <summary>
        /// Lấy thông tin chi tiết một sản phẩm sữa theo product_id.
        /// </summary>
        public async Task<SanPham?> GetByIdAsync(string productId)
        {
            if (string.IsNullOrWhiteSpace(productId))
            {
                return null;
            }

            return await _context.SanPhams
                .FirstOrDefaultAsync(p => p.ProductId == productId.Trim());
        }

        /// <summary>
        /// Tìm kiếm sản phẩm theo từ khóa khớp với tên, thương hiệu hoặc mô tả sản phẩm.
        /// </summary>
        public async Task<IEnumerable<SanPham>> SearchByKeywordAsync(string? keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
            {
                return await GetAllAsync();
            }

            string kw = keyword.Trim().ToLower();
            return await _context.SanPhams
                .AsNoTracking()
                .Where(p =>
                    p.Name.ToLower().Contains(kw) ||
                    p.Brand.ToLower().Contains(kw) ||
                    p.Description.ToLower().Contains(kw))
                .OrderBy(p => p.Name)
                .ToListAsync();
        }

        /// <summary>
        /// Lọc danh sách sản phẩm sữa đa tiêu chí: từ khóa, thương hiệu, loại sữa, độ tuổi, khoảng giá và tình trạng tồn kho.
        /// </summary>
        public async Task<IEnumerable<SanPham>> FilterAsync(
            string? keyword = null,
            string? brand = null,
            string? productType = null,
            string? ageSuitable = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            bool onlyInStock = false)
        {
            IQueryable<SanPham> query = _context.SanPhams.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string kw = keyword.Trim().ToLower();
                query = query.Where(p =>
                    p.Name.ToLower().Contains(kw) ||
                    p.Brand.ToLower().Contains(kw) ||
                    p.Description.ToLower().Contains(kw));
            }

            if (!string.IsNullOrWhiteSpace(brand))
            {
                string normalizedBrand = brand.Trim().ToLower();
                query = query.Where(p => p.Brand.ToLower() == normalizedBrand);
            }

            if (!string.IsNullOrWhiteSpace(productType))
            {
                string normalizedType = productType.Trim();
                query = query.Where(p => p.ProductType == normalizedType);
            }

            if (!string.IsNullOrWhiteSpace(ageSuitable))
            {
                string normalizedAge = ageSuitable.Trim().ToLower();
                query = query.Where(p => p.AgeSuitable.ToLower().Contains(normalizedAge));
            }

            if (minPrice.HasValue)
            {
                query = query.Where(p => p.UnitPrice >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                query = query.Where(p => p.UnitPrice <= maxPrice.Value);
            }

            if (onlyInStock)
            {
                query = query.Where(p => p.InStockQuantity > 0);
            }

            return await query
                .OrderBy(p => p.Name)
                .ToListAsync();
        }

        /// <summary>
        /// Kiểm tra xem sản phẩm đã từng xuất hiện trong bảng ChiTietDonHang hay chưa
        /// (phục vụ kiểm tra ràng buộc khóa ngoại trước khi xóa sản phẩm).
        /// </summary>
        public async Task<bool> HasOrderReferencesAsync(string productId)
        {
            if (string.IsNullOrWhiteSpace(productId))
            {
                return false;
            }

            return await _context.ChiTietDonHangs
                .AnyAsync(d => d.ProductId == productId.Trim());
        }

        /// <summary>
        /// Thêm mới một sản phẩm sữa vào bảng SanPham.
        /// </summary>
        public async Task<SanPham> AddAsync(SanPham product)
        {
            if (product == null)
            {
                throw new ArgumentNullException(nameof(product));
            }

            if (string.IsNullOrWhiteSpace(product.ProductId))
            {
                product.ProductId = $"PRD-{Guid.NewGuid().ToString("N")[..8].ToUpper()}";
            }

            await _context.SanPhams.AddAsync(product);
            await _context.SaveChangesAsync();
            return product;
        }

        /// <summary>
        /// Cập nhật thông tin hoặc tồn kho của sản phẩm sữa hiện có.
        /// </summary>
        public async Task<SanPham> UpdateAsync(SanPham product)
        {
            if (product == null)
            {
                throw new ArgumentNullException(nameof(product));
            }

            _context.SanPhams.Update(product);
            await _context.SaveChangesAsync();
            return product;
        }

        /// <summary>
        /// Xóa sản phẩm khỏi bảng SanPham theo product_id.
        /// </summary>
        public async Task<bool> DeleteAsync(string productId)
        {
            var product = await GetByIdAsync(productId);
            if (product == null)
            {
                return false;
            }

            _context.SanPhams.Remove(product);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
