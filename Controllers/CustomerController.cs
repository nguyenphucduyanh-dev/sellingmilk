using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MilkSalesSystem.Models;
using MilkSalesSystem.Services;

namespace MilkSalesSystem.Controllers
{
    /// <summary>
    /// DTO tiếp nhận dữ liệu cập nhật thông tin cá nhân khách hàng.
    /// </summary>
    public class UpdateCustomerProfileDto
    {
        public string Name { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO tiếp nhận từng dòng sản phẩm khi khách hàng đặt đơn mua sữa.
    /// </summary>
    public class OrderItemRequestDto
    {
        public string ProductId { get; set; } = string.Empty;
        public int Quantity { get; set; }
    }

    /// <summary>
    /// Controller xử lý các chức năng dành cho Khách hàng đã đăng nhập.
    /// Tương ứng Use Case Quản lý thông tin khách hàng (Sửa thông tin cá nhân, Xem lịch sử đơn hàng).
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CustomerController : ControllerBase
    {
        private readonly ICustomerService _customerService;

        public CustomerController(ICustomerService customerService)
        {
            _customerService = customerService ?? throw new ArgumentNullException(nameof(customerService));
        }

        /// <summary>
        /// Xem thông tin hồ sơ cá nhân của khách hàng đang đăng nhập.
        /// GET: /api/customer/profile
        /// </summary>
        [HttpGet("profile")]
        public async Task<IActionResult> GetMyProfile()
        {
            string? userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { success = false, message = "Vui lòng đăng nhập để xem thông tin cá nhân." });
            }

            var customer = await _customerService.GetCustomerProfileAsync(userId);
            if (customer == null)
            {
                return NotFound(new { success = false, message = "Không tìm thấy thông tin tài khoản." });
            }

            return Ok(new
            {
                success = true,
                data = new
                {
                    userId = customer.UserId,
                    name = customer.Name,
                    email = customer.Email,
                    phoneNumber = customer.PhoneNumber,
                    address = customer.Address,
                    userType = customer.UserType
                }
            });
        }

        /// <summary>
        /// Cập nhật thông tin cá nhân khách hàng (Họ tên, Số điện thoại, Địa chỉ).
        /// PUT: /api/customer/profile
        /// </summary>
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateCustomerProfileDto request)
        {
            string? userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { success = false, message = "Yêu cầu đăng nhập trước khi cập nhật hồ sơ." });
            }

            if (request == null)
            {
                return BadRequest(new { success = false, message = "Dữ liệu cập nhật không hợp lệ." });
            }

            var result = await _customerService.UpdateProfileInfoAsync(
                userId,
                request.Name,
                request.PhoneNumber,
                request.Address);

            if (!result.Success)
            {
                return BadRequest(new { success = false, message = result.Message });
            }

            return Ok(new
            {
                success = true,
                message = result.Message,
                data = new
                {
                    userId = result.Customer!.UserId,
                    name = result.Customer.Name,
                    email = result.Customer.Email,
                    phoneNumber = result.Customer.PhoneNumber,
                    address = result.Customer.Address
                }
            });
        }

        /// <summary>
        /// Xem lịch sử toàn bộ đơn hàng đã đặt của khách hàng đang đăng nhập.
        /// GET: /api/customer/orders
        /// </summary>
        [HttpGet("orders")]
        public async Task<IActionResult> GetMyOrderHistory()
        {
            string? userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { success = false, message = "Yêu cầu đăng nhập để xem lịch sử đơn hàng." });
            }

            var orders = await _customerService.ViewOrderHistoryAsync(userId);
            return Ok(new
            {
                success = true,
                total = orders.Count(),
                data = orders.Select(o => new
                {
                    orderId = o.OrderId,
                    orderDate = o.OrderDate,
                    totalAmount = o.TotalAmount,
                    status = o.Status,
                    items = o.ChiTietDonHangs.Select(d => new
                    {
                        chiTietId = d.ChiTietId,
                        productId = d.ProductId,
                        productName = d.SanPham?.Name ?? "Sản phẩm sữa",
                        quantity = d.Quantity,
                        unitPrice = d.UnitPrice,
                        subtotal = d.GetSubtotal()
                    })
                })
            });
        }

        /// <summary>
        /// Xem chi tiết một đơn hàng cụ thể của khách hàng.
        /// GET: /api/customer/orders/{orderId}
        /// </summary>
        [HttpGet("orders/{orderId}")]
        public async Task<IActionResult> GetOrderDetails(string orderId)
        {
            string? userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { success = false, message = "Yêu cầu đăng nhập." });
            }

            var order = await _customerService.ViewOrderDetailsAsync(userId, orderId);
            if (order == null)
            {
                return NotFound(new { success = false, message = $"Không tìm thấy đơn hàng '{orderId}'." });
            }

            return Ok(new
            {
                success = true,
                data = new
                {
                    orderId = order.OrderId,
                    orderDate = order.OrderDate,
                    totalAmount = order.TotalAmount,
                    status = order.Status,
                    items = order.ChiTietDonHangs.Select(d => new
                    {
                        productId = d.ProductId,
                        productName = d.SanPham?.Name ?? "Sản phẩm sữa",
                        quantity = d.Quantity,
                        unitPrice = d.UnitPrice,
                        subtotal = d.GetSubtotal()
                    })
                }
            });
        }

        /// <summary>
        /// Khách hàng tạo đơn đặt mua sản phẩm sữa mới.
        /// POST: /api/customer/orders
        /// </summary>
        [HttpPost("orders")]
        public async Task<IActionResult> CreateOrder([FromBody] List<OrderItemRequestDto> items)
        {
            string? userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { success = false, message = "Yêu cầu đăng nhập để đặt hàng." });
            }

            if (items == null || items.Count == 0)
            {
                return BadRequest(new { success = false, message = "Danh sách sản phẩm đặt mua không được rỗng." });
            }

            try
            {
                var detailEntities = items.Select(i => new ChiTietDonHang
                {
                    ProductId = i.ProductId,
                    Quantity = i.Quantity
                }).ToList();

                var createdOrder = await _customerService.PlaceOrderAsync(userId, detailEntities);
                return Created(string.Empty, new
                {
                    success = true,
                    message = "Đặt hàng thành công.",
                    orderId = createdOrder.OrderId,
                    totalAmount = createdOrder.TotalAmount,
                    status = createdOrder.Status
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        private string? GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier);
        }
    }
}
