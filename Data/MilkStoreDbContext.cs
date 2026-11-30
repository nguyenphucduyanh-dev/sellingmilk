using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using MilkSalesSystem.Models;

namespace MilkSalesSystem.Data
{
    /// <summary>
    /// Lớp ngữ cảnh cơ sở dữ liệu (DbContext) cho Hệ thống bán sữa.
    /// Quản lý phiên làm việc với CSDL, ánh xạ 4 bảng trong mô hình RDM và thiết lập các ràng buộc toàn vẹn dữ liệu.
    /// </summary>
    public class MilkStoreDbContext : DbContext
    {
        /// <summary>
        /// Khởi tạo MilkStoreDbContext thông qua Dependency Injection (từ Program.cs).
        /// </summary>
        /// <param name="options">Tùy chọn cấu hình kết nối cơ sở dữ liệu.</param>
        public MilkStoreDbContext(DbContextOptions<MilkStoreDbContext> options)
            : base(options)
        {
        }

        /// <summary>
        /// Constructor mặc định hỗ trợ các công cụ thiết kế/migration của Entity Framework Core.
        /// </summary>
        public MilkStoreDbContext()
        {
        }

        // =========================================================================
        // KHAI BÁO CÁC TẬP THỰC THỂ (DbSet) TƯƠNG ỨNG 4 BẢNG TRONG MÔ HÌNH RDM
        // =========================================================================

        /// <summary>
        /// Bảng NguoiDung: Lưu trữ tài khoản Khách hàng và Quản trị viên.
        /// </summary>
        public virtual DbSet<NguoiDung> NguoiDungs { get; set; } = null!;

        /// <summary>
        /// Bảng SanPham: Lưu trữ danh mục các sản phẩm sữa (MilkPowder, LiquidMilk, DairyProduct).
        /// </summary>
        public virtual DbSet<SanPham> SanPhams { get; set; } = null!;

        /// <summary>
        /// Bảng DonHang: Lưu trữ thông tin đơn đặt hàng của khách hàng.
        /// </summary>
        public virtual DbSet<DonHang> DonHangs { get; set; } = null!;

        /// <summary>
        /// Bảng ChiTietDonHang: Bảng trung gian giải quyết quan hệ N-N giữa DonHang và SanPham.
        /// </summary>
        public virtual DbSet<ChiTietDonHang> ChiTietDonHangs { get; set; } = null!;

        // =========================================================================
        // CẤU HÌNH CHUỖI KẾT NỐI DỰ PHÒNG (NẾU CHƯA ĐƯỢC CẤU HÌNH TỪ BÊN NGOÀI)
        // =========================================================================
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                // Chuỗi kết nối mặc định tới SQL Server LocalDB phục vụ phát triển & kiểm thử
                optionsBuilder.UseSqlServer(
                    "Server=(localdb)\\mssqllocaldb;Database=MilkSalesSystemDb;Trusted_Connection=True;MultipleActiveResultSets=true");
            }
        }

        // =========================================================================
        // CẤU HÌNH FLUENT API: KHÓA CHÍNH, KHÓA NGOẠI, RÀNG BUỘC & DỮ LIỆU MẪU
        // =========================================================================
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            ConfigureNguoiDungEntity(modelBuilder);
            ConfigureSanPhamEntity(modelBuilder);
            ConfigureDonHangEntity(modelBuilder);
            ConfigureChiTietDonHangEntity(modelBuilder);
            SeedInitialData(modelBuilder);
        }

        /// <summary>
        /// Cấu hình chi tiết bảng NguoiDung: Khóa chính, ràng buộc Unique cho Email và chỉ mục tìm kiếm.
        /// </summary>
        private static void ConfigureNguoiDungEntity(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<NguoiDung>(entity =>
            {
                entity.ToTable("NguoiDung");

                entity.HasKey(u => u.UserId)
                      .HasName("PK_NguoiDung");

                entity.Property(u => u.UserId)
                      .HasColumnName("user_id")
                      .HasMaxLength(36)
                      .IsRequired();

                entity.Property(u => u.Name)
                      .HasColumnName("name")
                      .HasMaxLength(150)
                      .IsRequired();

                entity.Property(u => u.Email)
                      .HasColumnName("email")
                      .HasMaxLength(150)
                      .IsRequired();

                // Đảm bảo mỗi Email chỉ được đăng ký một tài khoản duy nhất (Unique)
                entity.HasIndex(u => u.Email)
                      .IsUnique()
                      .HasDatabaseName("UQ_NguoiDung_Email");

                entity.Property(u => u.Password)
                      .HasColumnName("password")
                      .HasMaxLength(255)
                      .IsRequired();

                entity.Property(u => u.Address)
                      .HasColumnName("address")
                      .HasMaxLength(255)
                      .HasDefaultValue(string.Empty);

                entity.Property(u => u.PhoneNumber)
                      .HasColumnName("phone_number")
                      .HasMaxLength(20)
                      .HasDefaultValue(string.Empty);

                entity.Property(u => u.UserType)
                      .HasColumnName("user_type")
                      .HasMaxLength(30)
                      .HasDefaultValue(UserTypes.KhachHang)
                      .IsRequired();
            });
        }

        /// <summary>
        /// Cấu hình chi tiết bảng SanPham: Khóa chính, kiểu tiền tệ, chỉ mục theo tên/thương hiệu/loại sản phẩm.
        /// </summary>
        private static void ConfigureSanPhamEntity(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SanPham>(entity =>
            {
                entity.ToTable("SanPham");

                entity.HasKey(p => p.ProductId)
                      .HasName("PK_SanPham");

                entity.Property(p => p.ProductId)
                      .HasColumnName("product_id")
                      .HasMaxLength(36)
                      .IsRequired();

                entity.Property(p => p.Name)
                      .HasColumnName("name")
                      .HasMaxLength(200)
                      .IsRequired();

                entity.Property(p => p.Brand)
                      .HasColumnName("brand")
                      .HasMaxLength(100)
                      .IsRequired();

                entity.Property(p => p.Description)
                      .HasColumnName("description")
                      .HasColumnType("TEXT");

                entity.Property(p => p.UnitPrice)
                      .HasColumnName("unit_price")
                      .HasColumnType("decimal(18,2)")
                      .IsRequired();

                entity.Property(p => p.InStockQuantity)
                      .HasColumnName("in_stock_quantity")
                      .HasDefaultValue(0)
                      .IsRequired();

                entity.Property(p => p.Nutrition)
                      .HasColumnName("nutrition")
                      .HasColumnType("TEXT");

                entity.Property(p => p.Volume)
                      .HasColumnName("volume")
                      .HasMaxLength(50);

                entity.Property(p => p.AgeSuitable)
                      .HasColumnName("age_suitable")
                      .HasMaxLength(100);

                entity.Property(p => p.ProductType)
                      .HasColumnName("product_type")
                      .HasMaxLength(30)
                      .HasDefaultValue(ProductTypes.LiquidMilk)
                      .IsRequired();

                // Tạo chỉ mục tối ưu tốc độ tìm kiếm & lọc sản phẩm theo tên, thương hiệu và loại sữa
                entity.HasIndex(p => p.Name).HasDatabaseName("IX_SanPham_Name");
                entity.HasIndex(p => p.Brand).HasDatabaseName("IX_SanPham_Brand");
                entity.HasIndex(p => p.ProductType).HasDatabaseName("IX_SanPham_ProductType");
            });
        }

        /// <summary>
        /// Cấu hình chi tiết bảng DonHang và mối quan hệ 1 - N với NguoiDung.
        /// </summary>
        private static void ConfigureDonHangEntity(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<DonHang>(entity =>
            {
                entity.ToTable("DonHang");

                entity.HasKey(o => o.OrderId)
                      .HasName("PK_DonHang");

                entity.Property(o => o.OrderId)
                      .HasColumnName("order_id")
                      .HasMaxLength(36)
                      .IsRequired();

                entity.Property(o => o.UserId)
                      .HasColumnName("user_id")
                      .HasMaxLength(36)
                      .IsRequired();

                entity.Property(o => o.OrderDate)
                      .HasColumnName("order_date")
                      .IsRequired();

                entity.Property(o => o.TotalAmount)
                      .HasColumnName("total_amount")
                      .HasColumnType("decimal(18,2)")
                      .HasDefaultValue(0m)
                      .IsRequired();

                entity.Property(o => o.Status)
                      .HasColumnName("status")
                      .HasMaxLength(30)
                      .HasDefaultValue(OrderStatuses.Pending)
                      .IsRequired();

                // Quan hệ 1 NguoiDung - N DonHang
                // Dùng DeleteBehavior.Restrict để tránh xóa mất lịch sử đơn hàng khi thao tác trên tài khoản
                entity.HasOne(o => o.NguoiDung)
                      .WithMany(u => u.DonHangs)
                      .HasForeignKey(o => o.UserId)
                      .HasConstraintName("FK_DonHang_NguoiDung")
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(o => o.UserId).HasDatabaseName("IX_DonHang_UserId");
                entity.HasIndex(o => o.OrderDate).HasDatabaseName("IX_DonHang_OrderDate");
            });
        }

        /// <summary>
        /// Cấu hình chi tiết bảng trung gian ChiTietDonHang và mối quan hệ N-N giữa DonHang và SanPham.
        /// </summary>
        private static void ConfigureChiTietDonHangEntity(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ChiTietDonHang>(entity =>
            {
                entity.ToTable("ChiTietDonHang");

                entity.HasKey(d => d.ChiTietId)
                      .HasName("PK_ChiTietDonHang");

                entity.Property(d => d.ChiTietId)
                      .HasColumnName("chi_tiet_id")
                      .ValueGeneratedOnAdd();

                entity.Property(d => d.OrderId)
                      .HasColumnName("order_id")
                      .HasMaxLength(36)
                      .IsRequired();

                entity.Property(d => d.ProductId)
                      .HasColumnName("product_id")
                      .HasMaxLength(36)
                      .IsRequired();

                entity.Property(d => d.Quantity)
                      .HasColumnName("quantity")
                      .IsRequired();

                entity.Property(d => d.UnitPrice)
                      .HasColumnName("unit_price")
                      .HasColumnType("decimal(18,2)")
                      .IsRequired();

                // Quan hệ 1 DonHang - N ChiTietDonHang
                entity.HasOne(d => d.DonHang)
                      .WithMany(o => o.ChiTietDonHangs)
                      .HasForeignKey(d => d.OrderId)
                      .HasConstraintName("FK_ChiTietDonHang_DonHang")
                      .OnDelete(DeleteBehavior.Cascade);

                // Quan hệ 1 SanPham - N ChiTietDonHang
                // Dùng DeleteBehavior.Restrict để bảo vệ dữ liệu đơn hàng cũ nếu sản phẩm đã từng được bán
                entity.HasOne(d => d.SanPham)
                      .WithMany(p => p.ChiTietDonHangs)
                      .HasForeignKey(d => d.ProductId)
                      .HasConstraintName("FK_ChiTietDonHang_SanPham")
                      .OnDelete(DeleteBehavior.Restrict);

                // Tránh trùng lặp cùng một sản phẩm thành nhiều dòng rời rạc trong cùng một đơn hàng
                entity.HasIndex(d => new { d.OrderId, d.ProductId })
                      .IsUnique()
                      .HasDatabaseName("UQ_ChiTietDonHang_Order_Product");
            });
        }

        /// <summary>
        /// Khởi tạo dữ liệu mẫu ban đầu cho các bảng phục vụ chạy thử nghiệm hệ thống.
        /// </summary>
        private static void SeedInitialData(ModelBuilder modelBuilder)
        {
            // 1. Dữ liệu mẫu bảng NguoiDung (1 Quản trị viên + 1 Khách hàng)
            modelBuilder.Entity<NguoiDung>().HasData(
                new NguoiDung
                {
                    UserId = "USR-ADMIN-001",
                    Name = "Quản Trị Viên Hệ Thống",
                    Email = "admin@milkstore.vn",
                    Password = "HASHED_ADMIN_PASSWORD_123",
                    Address = "Quận 1, TP. Hồ Chí Minh",
                    PhoneNumber = "0901234567",
                    UserType = UserTypes.QuanTriVien
                },
                new NguoiDung
                {
                    UserId = "USR-CUST-001",
                    Name = "Nguyễn Văn An",
                    Email = "nguyenvanan@gmail.com",
                    Password = "HASHED_CUSTOMER_PASSWORD_123",
                    Address = "Quận Thủ Đức, TP. Hồ Chí Minh",
                    PhoneNumber = "0987654321",
                    UserType = UserTypes.KhachHang
                }
            );

            // 2. Dữ liệu mẫu bảng SanPham (đủ 3 phân loại: LiquidMilk, MilkPowder, DairyProduct)
            modelBuilder.Entity<SanPham>().HasData(
                new SanPham
                {
                    ProductId = "PRD-001",
                    Name = "Sữa tươi tiệt trùng Vinamilk 100% Có Đường",
                    Brand = "Vinamilk",
                    Description = "Sữa tươi nguyên chất giàu Canxi và Vitamin D3 giúp phát triển chiều cao.",
                    UnitPrice = 32000m,
                    InStockQuantity = 150,
                    Nutrition = "Năng lượng 73.2 kcal, Chất đạm 3.0g, Canxi 110mg / 100ml",
                    Volume = "Lốc 4 hộp x 180ml",
                    AgeSuitable = "Trẻ từ 1 tuổi trở lên và người lớn",
                    ProductType = ProductTypes.LiquidMilk
                },
                new SanPham
                {
                    ProductId = "PRD-002",
                    Name = "Sữa bột Abbott Grow 4",
                    Brand = "Abbott",
                    Description = "Công thức G-Power+ giàu dưỡng chất hỗ trợ phát triển trí não và chiều cao.",
                    UnitPrice = 385000m,
                    InStockQuantity = 45,
                    Nutrition = "DHA, Taurin, Cholin, Canxi, Vitamin D, Kẽm",
                    Volume = "Lon thiếc 900g",
                    AgeSuitable = "Trẻ từ 2 tuổi trở lên",
                    ProductType = ProductTypes.MilkPowder
                },
                new SanPham
                {
                    ProductId = "PRD-003",
                    Name = "Sữa chua ăn TH True Yogurt Có Đường",
                    Brand = "TH True Milk",
                    Description = "Lên men tự nhiên từ sữa tươi sạch trang trại TH, tốt cho hệ tiêu hóa.",
                    UnitPrice = 28000m,
                    InStockQuantity = 90,
                    Nutrition = "Lợi khuẩn Probiotics, Canxi, Vitamin nhóm B",
                    Volume = "Lốc 4 hộp x 100g",
                    AgeSuitable = "Mọi lứa tuổi",
                    ProductType = ProductTypes.DairyProduct
                }
            );
        }
    }
}
