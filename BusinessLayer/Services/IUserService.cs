using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BusinessLayer.DTOs;
using DataAccessLayer.Enum;

namespace BusinessLayer.Services
{
    public interface IUserService
    {
        Task<UserDTO> RegisterAsync(string username, string email, string password, UserRole role = UserRole.User);
        Task<UserDTO> LoginAsync(string emailOrUsername, string password);
    }
}
