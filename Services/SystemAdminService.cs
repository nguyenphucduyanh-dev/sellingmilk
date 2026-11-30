using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MilkSalesSystem.Models;
using MilkSalesSystem.Repositories;

namespace MilkSalesSystem.Services
{
    /// <summary>
    /// Báo cáo tổng quan trạng thái hệ thống phục vụ bảng điều khiển quản trị.
    /// </summary>
    public class SystemDashboardSummary
    {
        public int TotalCustomers { get; set; }
        public int TotalProducts { get; set; }
        public int OutOfStockProducts { get; set; }
        public int TotalOrders { get; set; }
        public decimal TotalCompletedRevenue { get; set; }
    }

    /// <summary>
    /// Giao diện điều phối quản trị hệ thống và kiểm soát phân quyền quản trị viên.
    /// Ánh xạ từ lớp GeneralSystemManager và SystemAdmin trong Sơ đồ lớp (Class Diagram).
    /// </summary>
    public interface ISystemAdminService
    {
        Task<bool> VerifyAdminPermissionAsync(string userId);
        Task<SystemDashboardSummary> GetSystemSummaryAsync();
        Task<IEnumerable<DonHang>> ManageAllOrdersAsync(string? statusFilter = null);
        Task<DonHang> ChangeOrderStatusAsync(string adminUserId, string orderId, string newStatus);
    }

    /// <summary>
    /// Lớp triển khai điều phối chung giữa các phân hệ người dùng, sản phẩm và đơn hàng.
    /// </summary>
    public class SystemAdminService : ISystemAdminService
    {
        private readonly IUserRepository _userRepository;
        private readonly IProductRepository _productRepository;
        private readonly IOrderRepository _orderRepository;

        public SystemAdminService(
            IUserRepository userRepository,
            IProductRepository productRepository,
            IOrderRepository orderRepository)
        {
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            _productRepository = productRepository ?? throw new ArgumentNullException(nameof(productRepository));
            _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        }

        /// <summary>
        /// Xác minh tài khoản có quyền Quản trị viên (QuanTriVien) hay không.
        /// </summary>
        public async Task<bool> VerifyAdminPermissionAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return false;
            }

            var user = await _userRepository.GetByIdAsync(userId);
            return user != null && user.IsAdmin();
        }

        /// <summary>
        /// Tổng hợp số liệu thống kê toàn hệ thống (khách hàng, sản phẩm sữa, tồn kho, đơn hàng, doanh thu).
        /// </summary>
        public async Task<SystemDashboardSummary> GetSystemSummaryAsync()
        {
            var customers = (await _userRepository.GetAllCustomersAsync()).ToList();
            var products = (await _productRepository.GetAllAsync()).ToList();
            var orders = (await _orderRepository.GetAllOrdersAsync()).ToList();

            decimal revenue = orders
                .Where(o => string.Equals(o.Status, OrderStatuses.Completed, StringComparison.OrdinalIgnoreCase))
                .Sum(o => o.TotalAmount);

            return new SystemDashboardSummary
            {
                TotalCustomers = customers.Count,
                TotalProducts = products.Count,
                OutOfStockProducts = products.Count(p => p.InStockQuantity <= 0),
                TotalOrders = orders.Count,
                TotalCompletedRevenue = revenue
            };
        }

        /// <summary>
        /// Truy xuất toàn bộ danh sách đơn hàng trên hệ thống phục vụ tác vụ quản lý đơn hàng (manageOrders()).
        /// </summary>
        public async Task<IEnumerable<DonHang>> ManageAllOrdersAsync(string? statusFilter = null)
        {
            return await _orderRepository.GetAllOrdersAsync(statusFilter);
        }

        /// <summary>
        /// Cho phép Quản trị viên cập nhật trạng thái xử lý của đơn hàng.
        /// </summary>
        public async Task<DonHang> ChangeOrderStatusAsync(string adminUserId, string orderId, string newStatus)
        {
            bool isAdmin = await VerifyAdminPermissionAsync(adminUserId);
            if (!isAdmin)
            {
                throw new UnauthorizedAccessException("Tài khoản không có quyền Quản trị viên để thực hiện thao tác này.");
            }

            return await _orderRepository.UpdateOrderStatusAsync(orderId, newStatus);
        }
    }
}
