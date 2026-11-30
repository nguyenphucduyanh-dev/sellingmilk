using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MilkSalesSystem.Services;

namespace MilkSalesSystem.Controllers
{
    /// <summary>
    /// Controller công khai phục vụ khách hàng và khách vãng lai khai thác danh mục sữa.
    /// Tương ứng Use Case Xem sản phẩm (danh sách, chi tiết, lọc) & Use Case Tìm kiếm sản phẩm.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [AllowAnonymous]
    public class ProductController : ControllerBase
    {
        private readonly IProductCatalogService _productCatalogService;

        public ProductController(IProductCatalogService productCatalogService)
        {
            _productCatalogService = productCatalogService ?? throw new ArgumentNullException(nameof(productCatalogService));
        }

        /// <summary>
        /// Lấy danh sách toàn bộ sản phẩm sữa.
        /// GET: /api/product
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAllProducts()
        {
            var products = await _productCatalogService.ViewProductListAsync();
            return Ok(new
            {
                success = true,
                total = products.Count(),
                data = products
            });
        }

        /// <summary>
        /// Xem thông tin chi tiết của một sản phẩm sữa theo mã product_id.
        /// GET: /api/product/{id}
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetProductDetails(string id)
        {
            var product = await _productCatalogService.ViewProductDetailsAsync(id);
            if (product == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = $"Không tìm thấy sản phẩm với mã '{id}'."
                });
            }

            return Ok(new
            {
                success = true,
                data = product
            });
        }

        /// <summary>
        /// Tìm kiếm sản phẩm sữa theo từ khóa (tên sản phẩm, thương hiệu, mô tả).
        /// GET: /api/product/search?keyword=vinamilk
        /// </summary>
        [HttpGet("search")]
        public async Task<IActionResult> SearchProducts([FromQuery] string? keyword)
        {
            var results = await _productCatalogService.SearchProductsAsync(keyword);
            return Ok(new
            {
                success = true,
                keyword = keyword ?? string.Empty,
                total = results.Count(),
                data = results
            });
        }

        /// <summary>
        /// Lọc danh sách sản phẩm sữa đa tiêu chí: từ khóa, thương hiệu, loại sữa, độ tuổi, khoảng giá, còn hàng.
        /// GET: /api/product/filter?brand=Abbott&amp;productType=MilkPowder&amp;minPrice=100000&amp;maxPrice=500000
        /// </summary>
        [HttpGet("filter")]
        public async Task<IActionResult> FilterProducts(
            [FromQuery] string? keyword = null,
            [FromQuery] string? brand = null,
            [FromQuery] string? productType = null,
            [FromQuery] string? ageSuitable = null,
            [FromQuery] decimal? minPrice = null,
            [FromQuery] decimal? maxPrice = null,
            [FromQuery] bool onlyInStock = false)
        {
            try
            {
                var filtered = await _productCatalogService.FilterProductsAsync(
                    keyword, brand, productType, ageSuitable, minPrice, maxPrice, onlyInStock);

                return Ok(new
                {
                    success = true,
                    total = filtered.Count(),
                    data = filtered
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
    }
}
