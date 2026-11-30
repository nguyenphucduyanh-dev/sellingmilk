using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MilkSalesSystem.Models;
using MilkSalesSystem.Services;

namespace MilkSalesSystem.Controllers
{
    /// <summary>
    /// DTO tiếp nhận dữ liệu thêm mới hoặc cập nhật sản phẩm sữa từ trang Quản trị.
    /// </summary>
    public class ProductUpsertDto
    {
        public string Name { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int InStockQuantity { get; set; }
        public string Nutrition { get; set; } = string.Empty;
        public string Volume { get; set; } = string.Empty;
        public string AgeSuitable { get; set; } = string.Empty;
        public string ProductType { get; set; } = ProductTypes.LiquidMilk;
    }

    /// <summary>
    /// Controller chuyên biệt dành cho Quản trị viên (QuanTriVien) quản lý danh mục sản phẩm sữa và hệ thống.
    /// Tương ứng Use Case Quản lý sản phẩm (Thêm, Cập nhật, Xóa sản phẩm).
    /// </summary>
    [ApiController]
    [Route("api/admin/products")]
    [Authorize(Roles = UserTypes.QuanTriVien)]
    public class AdminProductController : ControllerBase
    {
        private readonly IProductCatalogService _productCatalogService;
        private readonly ISystemAdminService _systemAdminService;

        public AdminProductController(
            IProductCatalogService productCatalogService,
            ISystemAdminService systemAdminService)
        {
            _productCatalogService = productCatalogService ?? throw new ArgumentNullException(nameof(productCatalogService));
            _systemAdminService = systemAdminService ?? throw new ArgumentNullException(nameof(systemAdminService));
        }

        /// <summary>
        /// Thêm mới một sản phẩm sữa vào hệ thống.
        /// POST: /api/admin/products
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> AddProduct([FromBody] ProductUpsertDto request)
        {
            if (request == null)
            {
                return BadRequest(new { success = false, message = "Dữ liệu sản phẩm gửi lên không hợp lệ." });
            }

            var entity = new SanPham
            {
                Name = request.Name,
                Brand = request.Brand,
                Description = request.Description,
                UnitPrice = request.UnitPrice,
                InStockQuantity = request.InStockQuantity,
                Nutrition = request.Nutrition,
                Volume = request.Volume,
                AgeSuitable = request.AgeSuitable,
                ProductType = request.ProductType
            };

            var result = await _productCatalogService.AddProductAsync(entity);
            if (!result.Success)
            {
                return BadRequest(new { success = false, message = result.Message });
            }

            return CreatedAtAction(
                nameof(ProductController.GetProductDetails),
                "Product",
                new { id = result.Product!.ProductId },
                new
                {
                    success = true,
                    message = result.Message,
                    data = result.Product
                });
        }

        /// <summary>
        /// Cập nhật thông tin chi tiết của một sản phẩm sữa theo product_id.
        /// PUT: /api/admin/products/{id}
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProduct(string id, [FromBody] ProductUpsertDto request)
        {
            if (request == null)
            {
                return BadRequest(new { success = false, message = "Dữ liệu cập nhật sản phẩm không hợp lệ." });
            }

            var updatedEntity = new SanPham
            {
                Name = request.Name,
                Brand = request.Brand,
                Description = request.Description,
                UnitPrice = request.UnitPrice,
                InStockQuantity = request.InStockQuantity,
                Nutrition = request.Nutrition,
                Volume = request.Volume,
                AgeSuitable = request.AgeSuitable,
                ProductType = request.ProductType
            };

            var result = await _productCatalogService.UpdateProductDetailsAsync(id, updatedEntity);
            if (!result.Success)
            {
                return BadRequest(new { success = false, message = result.Message });
            }

            return Ok(new
            {
                success = true,
                message = result.Message,
                data = result.Product
            });
        }

        /// <summary>
        /// Xóa sản phẩm sữa theo product_id (hoặc chuyển ngừng kinh doanh nếu đã phát sinh đơn hàng).
        /// DELETE: /api/admin/products/{id}
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProduct(string id)
        {
            var result = await _productCatalogService.RemoveProductAsync(id);
            if (!result.Success)
            {
                return BadRequest(new
                {
                    success = false,
                    message = result.Message,
                    data = result.Product
                });
            }

            return Ok(new
            {
                success = true,
                message = result.Message
            });
        }

        /// <summary>
        /// Lấy số liệu thống kê tổng quan hệ thống dành cho Bảng điều khiển Quản trị.
        /// GET: /api/admin/products/dashboard-summary
        /// </summary>
        [HttpGet("dashboard-summary")]
        public async Task<IActionResult> GetDashboardSummary()
        {
            string? adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(adminId) || !await _systemAdminService.VerifyAdminPermissionAsync(adminId))
            {
                return Forbid();
            }

            var summary = await _systemAdminService.GetSystemSummaryAsync();
            return Ok(new
            {
                success = true,
                data = summary
            });
        }
    }
}
