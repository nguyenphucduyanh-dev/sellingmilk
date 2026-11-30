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
    /// Giao diện định nghĩa các thao tác truy xuất dữ liệu cho DonHang và ChiTietDonHang.
    /// Ánh xạ từ lớp OrderRepository trong Sơ đồ lớp (Class Diagram).
    /// </summary>
    public interface IOrderRepository
    {
        Task<IEnumerable<DonHang>> GetOrdersByUserIdAsync(string userId);
        Task<DonHang?> GetOrderByIdWithDetailsAsync(string orderId);
        Task<IEnumerable<DonHang>> GetAllOrdersAsync(string? status = null);
        Task<DonHang> CreateOrderAsync(DonHang order);
        Task<DonHang> UpdateOrderStatusAsync(string orderId, string newStatus);
    }

    /// <summary>
    /// Lớp triển khai truy xuất lịch sử đơn hàng, chi tiết sản phẩm trong đơn và cập nhật trạng thái đơn.
    /// </summary>
    public class OrderRepository : IOrderRepository
    {
        private readonly MilkStoreDbContext _context;

        public OrderRepository(MilkStoreDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <summary>
        /// Lấy toàn bộ lịch sử đơn hàng của một khách hàng theo user_id, kèm chi tiết từng mặt hàng sữa.
        /// </summary>
        public async Task<IEnumerable<DonHang>> GetOrdersByUserIdAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Enumerable.Empty<DonHang>();
            }

            return await _context.DonHangs
                .AsNoTracking()
                .Include(o => o.ChiTietDonHangs)
                    .ThenInclude(d => d.SanPham)
                .Where(o => o.UserId == userId.Trim())
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();
        }

        /// <summary>
        /// Truy xuất chi tiết một đơn hàng cụ thể (bao gồm thông tin khách hàng và danh sách sản phẩm mua).
        /// </summary>
        public async Task<DonHang?> GetOrderByIdWithDetailsAsync(string orderId)
        {
            if (string.IsNullOrWhiteSpace(orderId))
            {
                return null;
            }

            return await _context.DonHangs
                .Include(o => o.NguoiDung)
                .Include(o => o.ChiTietDonHangs)
                    .ThenInclude(d => d.SanPham)
                .FirstOrDefaultAsync(o => o.OrderId == orderId.Trim());
        }

        /// <summary>
        /// Lấy danh sách tất cả đơn hàng trên hệ thống (có thể lọc theo trạng thái đơn).
        /// </summary>
        public async Task<IEnumerable<DonHang>> GetAllOrdersAsync(string? status = null)
        {
            IQueryable<DonHang> query = _context.DonHangs
                .AsNoTracking()
                .Include(o => o.NguoiDung)
                .Include(o => o.ChiTietDonHangs)
                    .ThenInclude(d => d.SanPham);

            if (!string.IsNullOrWhiteSpace(status))
            {
                string normalizedStatus = status.Trim();
                query = query.Where(o => o.Status == normalizedStatus);
            }

            return await query
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();
        }

        /// <summary>
        /// Lưu đơn hàng mới cùng danh sách chi tiết sản phẩm trong một giao dịch (Transaction) toàn vẹn,
        /// đồng thời trừ tồn kho tương ứng ở bảng SanPham.
        /// </summary>
        public async Task<DonHang> CreateOrderAsync(DonHang order)
        {
            if (order == null)
            {
                throw new ArgumentNullException(nameof(order));
            }

            if (order.ChiTietDonHangs == null || !order.ChiTietDonHangs.Any())
            {
                throw new InvalidOperationException("Đơn hàng phải có ít nhất một sản phẩm.");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                if (string.IsNullOrWhiteSpace(order.OrderId))
                {
                    order.OrderId = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";
                }

                foreach (var item in order.ChiTietDonHangs)
                {
                    item.OrderId = order.OrderId;
                    var product = await _context.SanPhams
                        .FirstOrDefaultAsync(p => p.ProductId == item.ProductId);

                    if (product == null)
                    {
                        throw new KeyNotFoundException($"Không tìm thấy sản phẩm với mã '{item.ProductId}'.");
                    }

                    // Giảm tồn kho và kiểm tra đủ hàng
                    product.AdjustStock(-item.Quantity);
                    item.UnitPrice = product.UnitPrice;
                }

                order.RecalculateTotalAmount();
                await _context.DonHangs.AddAsync(order);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
                return order;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        /// <summary>
        /// Cập nhật trạng thái đơn hàng (ví dụ: DangXuLy -> DangGiao -> DaHoanThanh / DaHuy).
        /// </summary>
        public async Task<DonHang> UpdateOrderStatusAsync(string orderId, string newStatus)
        {
            var order = await GetOrderByIdWithDetailsAsync(orderId);
            if (order == null)
            {
                throw new KeyNotFoundException($"Không tìm thấy đơn hàng với mã '{orderId}'.");
            }

            order.UpdateStatus(newStatus);
            await _context.SaveChangesAsync();
            return order;
        }
    }
}
