using System;
using System.Threading.Tasks;
using BusinessLayer.DTOs;
using DataAccessLayer.Entities;
using DataAccessLayer.Enum;
using DataAccessLayer.Repository;

namespace BusinessLayer.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _repo;

        public UserService(IUserRepository repo) => _repo = repo;

        public async Task<UserDTO> RegisterAsync(string username, string email, string password, UserRole role = UserRole.User)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                return new() { Success = false, Error = "Thiếu username/email/password" };

            if (await _repo.UsernameExistsAsync(username.Trim()))
                return new() { Success = false, Error = "Username đã tồn tại" };

            if (await _repo.EmailExistsAsync(email.Trim()))
                return new() { Success = false, Error = "Email đã tồn tại" };

            var user = new Users
            {
                Username = username.Trim(),
                Email = email.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                // nếu entity có Role/IsActive thì dùng, không thì bỏ
                Role = (DataAccessLayer.Enum.UserRole)role,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _repo.CreateAsync(user);

            return new()
            {
                Success = true,
                UserId = user.Id,
                Username = user.Username,
                Email = user.Email,
                Role = role.ToString(),
            };
        }

        public async Task<UserDTO> LoginAsync(string emailOrUsername, string password)
        {
            if (string.IsNullOrWhiteSpace(emailOrUsername) || string.IsNullOrWhiteSpace(password))
                return new() { Success = false, Error = "Thiếu thông tin đăng nhập" };

            Users? user = emailOrUsername.Contains("@")
                ? await _repo.GetByEmailAsync(emailOrUsername.Trim())
                : await _repo.GetByUsernameAsync(emailOrUsername.Trim());

            if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
                return new() { Success = false, Error = "Email hoặc mật khẩu sai" };

            if (user is { IsActive: false })
                return new() { Success = false, Error = "Tài khoản đã bị khóa" };

            return new()
            {
                Success = true,
                UserId = user.Id,
                Username = user.Username,
                Email = user.Email,
                Role = user.Role.ToString()
            };
        }
    }
}
