using System;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using MilkSalesSystem.Data;
using MilkSalesSystem.Repositories;
using MilkSalesSystem.Services;

var builder = WebApplication.CreateBuilder(args);

// =========================================================================
// 1. CẤU HÌNH KẾT NỐI CƠ SỞ DỮ LIỆU (MilkStoreDbContext - SQL Server)
// =========================================================================
string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Server=(localdb)\\mssqllocaldb;Database=MilkSalesSystemDb;Trusted_Connection=True;MultipleActiveResultSets=true";

builder.Services.AddDbContext<MilkStoreDbContext>(options =>
{
    options.UseSqlServer(connectionString);
});

// =========================================================================
// 2. ĐĂNG KÝ DEPENDENCY INJECTION CHO TẦNG REPOSITORY VÀ SERVICE
// =========================================================================
// Tầng Truy xuất Dữ liệu (Repositories)
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();

// Tầng Xử lý Nghiệp vụ (Services)
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IProductCatalogService, ProductCatalogService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<ISystemAdminService, SystemAdminService>();

// =========================================================================
// 3. CẤU HÌNH XÁC THỰC JWT BEARER AUTHENTICATION & PHÂN QUYỀN
// =========================================================================
string jwtSecretKey = builder.Configuration["Jwt:Key"]
    ?? "MilkSalesSystem_SuperSecretKey_ForJWT_Authentication_2026!";
string jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "MilkSalesSystem";
string jwtAudience = builder.Configuration["Jwt:Audience"] ?? "MilkSalesSystemUsers";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false; // Cho phép chạy HTTP trong môi trường phát triển cục bộ
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecretKey)),
        ValidateIssuer = true,
        ValidIssuer = jwtIssuer,
        ValidateAudience = true,
        ValidAudience = jwtAudience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

// =========================================================================
// 4. CẤU HÌNH CONTROLLERS, JSON SERIALIZATION & CORS CHO GIAO DIỆN HTML/CSS
// =========================================================================
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Ngăn lỗi vòng lặp tham chiếu khi serialize quan hệ 1-N (DonHang <-> ChiTietDonHang)
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });

// Cho phép giao diện HTML/CSS (chạy từ Live Server hoặc cùng host) gọi API
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Tích hợp Swagger / OpenAPI để kiểm thử trực tiếp các endpoint API
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// =========================================================================
// 5. TỰ ĐỘNG KHỞI TẠO CSDL & DỮ LIỆU MẪU KHI CHẠY ỨNG DỤNG LẦN ĐẦU
// =========================================================================
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<MilkStoreDbContext>();
    // Đảm bảo CSDL và 4 bảng (NguoiDung, SanPham, DonHang, ChiTietDonHang) được tạo cùng Seed Data
    dbContext.Database.EnsureCreated();
}

// =========================================================================
// 6. CẤU HÌNH HTTP REQUEST PIPELINE (MIDDLEWARE)
// =========================================================================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Hệ Thống Bán Sữa API v1");
        options.RoutePrefix = "swagger"; // Truy cập tài liệu API tại /swagger
    });
}

app.UseHttpsRedirection();

// Phục vụ trực tiếp các file giao diện HTML, CSS, JS đặt trong thư mục wwwroot/
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();

app.UseCors("AllowFrontend");

// Kích hoạt xác thực JWT trước khi kiểm tra phân quyền [Authorize]
app.UseAuthentication();
app.UseAuthorization();

// Ánh xạ toàn bộ các Controller (AuthController, ProductController, CustomerController, AdminProductController)
app.MapControllers();

app.Run();
