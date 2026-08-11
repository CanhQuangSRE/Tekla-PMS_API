using SRE_Tekla_API.DTOs;

namespace SRE_Tekla_API.Interface
{
    public interface IUserService
    {
        Task<List<UserDtos>> GetAllUsersAsync();
        Task<UserDtos?> GetUserByIdAsync(int id);
        Task<bool> UpdateUserRoleAsync(UpdateRoleDto dto);
    }
}
