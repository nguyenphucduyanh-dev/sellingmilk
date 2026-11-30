using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using MilkSalesSystem.Models;
using MilkSalesSystem.Repositories;

namespace MilkSalesSystem.Services
{
    /// <summary>
    /// Kết quả thao tác cập nhật thông tin khách hàng.
    /// </summary>
    public class CustomerOperationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public NguoiDung? Customer { get; set; }
    }

    /// <summary>
    /// Giao diện dịch vụ quản lý thông tin khách hàng và lịch sử đơn hàng.
    /// Ánh xạ từ lớp CustomerManager trong Sơ đồ lớp (Class Diagram).
    /// </summary>
    public interface ICustomerService
    {
        Task<NguoiDung?> GetCustomerProfileAsync(string userId);
        Task<CustomerOperationResult> UpdateProfileInfoAsync(
            string userId,
            string newName,
            string newPhoneNumber,
            string newAddress);

        Task<IEnumerable<DonHang>> ViewOrderHistoryAsync(string userId);
        Task<DonHang?> ViewOrderDetailsAsync(string userId, string orderId);
        Task<IEnumerable<NguoiDung>> FilterCustomersAsync(string? keyword);
        Task<DonHang> PlaceOrderAsync(string userId, List<ChiTietDonHang> items);
    }

    /// <summary>
    /// Lớp triển khai nghiệp vụ quản lý thông tin cá nhân khách hàng và truy xuất lịch sử đơn hàng.
    /// </summary>
    public class CustomerService : ICustomerService
    {
        private readonly IUserRepository _userRepository;
        private readonly IOrderRepository _orderRepository;

        public CustomerService(IUserRepository userRepository, IOrderRepository orderRepository)
        {
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        }

        /// <summary>
        /// Lấy thông tin hồ sơ cá nhân hiện tại của khách hàng.
        /// </summary>
        public async Task<NguoiDung?> GetCustomerProfileAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            return await _userRepository.GetByIdAsync(userId);
        }

        /// <summary>
        /// Cập nhật thông tin cá nhân của khách hàng (tương ứng updateProfileInfo()).
        /// </summary>
        public async Task<CustomerOperationResult> UpdateProfileInfoAsync(
            string userId,
            string newName,
            string newPhoneNumber,
            string newAddress)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return new CustomerOperationResult { Success = false, Message = "Mã người dùng không hợp lệ." };
            }

            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
            {
                return new CustomerOperationResult { Success = false, Message = "Không tìm thấy tài khoản người dùng." };
            }

            if (string.IsNullOrWhiteSpace(newName))
            {
                return new CustomerOperationResult { Success = false, Message = "Họ và tên không được để trống." };
            }

            if (!string.IsNullOrWhiteSpace(newPhoneNumber) &&
                !Regex.IsMatch(newPhoneNumber.Trim(), @"^(0|\+84)[0-9]{9,10}$"))
            {
                return new CustomerOperationResult
                {
                    Success = false,
                    Message = "Số điện thoại mới không đúng định dạng hợp lệ."
                };
            }

            user.UpdateProfile(newName, newPhoneNumber, newAddress);
            var updatedUser = await _userRepository.UpdateAsync(user);

            return new CustomerOperationResult
            {
                Success = true,
                Message = "Cập nhật thông tin cá nhân thành công.",
                Customer = updatedUser
            };
        }

        /// <summary>
        /// Xem danh sách lịch sử các đơn hàng đã đặt của khách hàng (tương ứng viewOrderHistory()).
        /// </summary>
        public async Task<IEnumerable<DonHang>> ViewOrderHistoryAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("Mã khách hàng không được để trống.", nameof(userId));
            }

            return await _orderRepository.GetOrdersByUserIdAsync(userId);
        }

        /// <summary>
        /// Xem chi tiết một đơn hàng cụ thể và đảm bảo đơn hàng đó thuộc về chính khách hàng đang yêu cầu.
        /// </summary>
        public async Task<DonHang?> ViewOrderDetailsAsync(string userId, string orderId)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(orderId))
            {
                return null;
            }

            var order = await _orderRepository.GetOrderByIdWithDetailsAsync(orderId);
            if (order == null || !string.Equals(order.UserId, userId.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return order;
        }

        /// <summary>
        /// Lọc danh sách khách hàng phục vụ tra cứu quản trị (tương ứng filterCustomers()).
        /// </summary>
        public async Task<IEnumerable<NguoiDung>> FilterCustomersAsync(string? keyword)
        {
            return await _userRepository.FilterCustomersAsync(keyword);
        }

        /// <summary>
        /// Tạo đơn hàng mới cho khách hàng và cập nhật tồn kho sản phẩm tương ứng.
        /// </summary>
        public async Task<DonHang> PlaceOrderAsync(string userId, List<ChiTietDonHang> items)
        {
            var customer = await _userRepository.GetByIdAsync(userId);
            if (customer == null)
            {
                throw new KeyNotFoundException("Không tìm thấy thông tin khách hàng đặt đơn.");
            }

            var order = new DonHang
            {
                OrderId = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}",
                UserId = customer.UserId,
                OrderDate = DateTime.UtcNow,
                Status = OrderStatuses.Pending,
                ChiTietDonHangs = items
            };

            return await _orderRepository.CreateOrderAsync(order);
        }
    }
}
