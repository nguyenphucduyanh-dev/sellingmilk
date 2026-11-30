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
    /// Giao diện định nghĩa các thao tác truy xuất dữ liệu cho thực thể NguoiDung.
    /// Ánh xạ từ lớp UserRepository trong Sơ đồ lớp (Class Diagram).
    /// </summary>
    public interface IUserRepository
    {
        Task<NguoiDung?> GetByIdAsync(string userId);
        Task<NguoiDung?> GetByEmailAsync(string email);
        Task<bool> ExistsByEmailAsync(string email);
        Task<IEnumerable<NguoiDung>> GetAllCustomersAsync();
        Task<IEnumerable<NguoiDung>> FilterCustomersAsync(string? keyword);
        Task<NguoiDung> AddAsync(NguoiDung user);
        Task<NguoiDung> UpdateAsync(NguoiDung user);
        Task<bool> DeleteAsync(string userId);
    }

    /// <summary>
    /// Lớp triển khai truy xuất dữ liệu bảng NguoiDung thông qua MilkStoreDbContext.
    /// </summary>
    public class UserRepository : IUserRepository
    {
        private readonly MilkStoreDbContext _context;

        public UserRepository(MilkStoreDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <summary>
        /// Tìm người dùng theo khóa chính user_id.
        /// </summary>
        public async Task<NguoiDung?> GetByIdAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            return await _context.NguoiDungs
                .FirstOrDefaultAsync(u => u.UserId == userId.Trim());
        }

        /// <summary>
        /// Tìm người dùng theo địa chỉ email (phục vụ đăng nhập và kiểm tra trùng email).
        /// </summary>
        public async Task<NguoiDung?> GetByEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return null;
            }

            string normalizedEmail = email.Trim().ToLower();
            return await _context.NguoiDungs
                .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);
        }

        /// <summary>
        /// Kiểm tra xem địa chỉ email đã tồn tại trong bảng NguoiDung hay chưa.
        /// </summary>
        public async Task<bool> ExistsByEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return false;
            }

            string normalizedEmail = email.Trim().ToLower();
            return await _context.NguoiDungs
                .AnyAsync(u => u.Email.ToLower() == normalizedEmail);
        }

        /// <summary>
        /// Lấy danh sách toàn bộ tài khoản có vai trò Khách hàng (KhachHang).
        /// </summary>
        public async Task<IEnumerable<NguoiDung>> GetAllCustomersAsync()
        {
            return await _context.NguoiDungs
                .AsNoTracking()
                .Where(u => u.UserType == UserTypes.KhachHang)
                .OrderBy(u => u.Name)
                .ToListAsync();
        }

        /// <summary>
        /// Lọc danh sách khách hàng theo từ khóa (họ tên, email hoặc số điện thoại).
        /// </summary>
        public async Task<IEnumerable<NguoiDung>> FilterCustomersAsync(string? keyword)
        {
            IQueryable<NguoiDung> query = _context.NguoiDungs
                .AsNoTracking()
                .Where(u => u.UserType == UserTypes.KhachHang);

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string kw = keyword.Trim().ToLower();
                query = query.Where(u =>
                    u.Name.ToLower().Contains(kw) ||
                    u.Email.ToLower().Contains(kw) ||
                    u.PhoneNumber.Contains(kw));
            }

            return await query
                .OrderBy(u => u.Name)
                .ToListAsync();
        }

        /// <summary>
        /// Thêm mới một bản ghi người dùng vào bảng NguoiDung.
        /// </summary>
        public async Task<NguoiDung> AddAsync(NguoiDung user)
        {
            if (user == null)
            {
                throw new ArgumentNullException(nameof(user));
            }

            if (string.IsNullOrWhiteSpace(user.UserId))
            {
                user.UserId = $"USR-{Guid.NewGuid().ToString("N")[..8].ToUpper()}";
            }

            await _context.NguoiDungs.AddAsync(user);
            await _context.SaveChangesAsync();
            return user;
        }

        /// <summary>
        /// Cập nhật thông tin hồ sơ người dùng hiện có.
        /// </summary>
        public async Task<NguoiDung> UpdateAsync(NguoiDung user)
        {
            if (user == null)
            {
                throw new ArgumentNullException(nameof(user));
            }

            _context.NguoiDungs.Update(user);
            await _context.SaveChangesAsync();
            return user;
        }

        /// <summary>
        /// Xóa tài khoản người dùng khỏi CSDL nếu chưa có lịch sử đơn hàng ràng buộc.
        /// </summary>
        public async Task<bool> DeleteAsync(string userId)
        {
            var user = await GetByIdAsync(userId);
            if (user == null)
            {
                return false;
            }

            _context.NguoiDungs.Remove(user);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
