using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SRE_Tekla_API.Constants;
using SRE_Tekla_API.DTOs;
using SRE_Tekla_API.Interface;

namespace SRE_Tekla_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] 
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;

        public UserController(IUserService userService)
        {
            _userService = userService;
        }

        /// <summary>
        /// Lấy danh sách tất cả Người dùng (Admin Only)
        /// </summary>
        [Authorize(Roles = Roles.Admin)] 
        [HttpGet]
        public async Task<ActionResult<List<UserDtos>>> GetAllUsers()
        {
            var users = await _userService.GetAllUsersAsync();
            return Ok(users);
        }

        /// <summary>
        /// Lấy thông tin 1 Người dùng theo ID (Admin Only)
        /// </summary>
        [Authorize(Roles = Roles.Admin)] 
        [HttpGet("{id}")]
        public async Task<ActionResult<UserDtos>> GetUserById(int id)
        {
            var user = await _userService.GetUserByIdAsync(id);
            if (user == null) return NotFound(new { Message = "Không tìm thấy người dùng." });
            return Ok(user);
        }

        /// <summary>
        /// Thay đổi Role của Người dùng (Admin Only)
        /// </summary>
        [Authorize(Roles = Roles.Admin)]
        [HttpPut("change-role")]
        public async Task<IActionResult> UpdateRole([FromBody] UpdateRoleDto dto)
        {
            if (dto.NewRole != Roles.Admin && dto.NewRole != Roles.User)
            {
                return BadRequest(new { Message = "Role không hợp lệ. Phải là Admin, User hoặc BIMManager." });
            }

            var success = await _userService.UpdateUserRoleAsync(dto);
            if (!success) return NotFound(new { Message = "Không tìm thấy User cần cập nhật." });

            return Ok(new { Message = $"Đã nâng/hạ quyền cho User ID {dto.UserId} thành {dto.NewRole}" });
        }
    }
}
