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
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        public async Task<ActionResult<AuthResponseDto>> Register([FromBody] RegisterDto dto)
        {
            var result = await _authService.RegisterAsync(dto);
            if (!result.Success) return BadRequest(result);
            return Ok(result);
        }

        [HttpPost("login")]
        public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginDto dto)
        {
            var result = await _authService.LoginAsync(dto);
            if (!result.Success) return Unauthorized(result);
            return Ok(result);
        }

        // ========================================================
        // ENDPOINTS QUẢN LÝ API KEY CHO BÊN BÊN NGOÀI (PMS/SAP)
        // ========================================================

        /// <summary>
        /// Tạo mới API Key có thời hạn (Yêu cầu đăng nhập Admin)
        /// </summary>
        [Authorize(Roles = $"{Roles.Admin}")]
        [HttpPost("api-key/generate")]
        public async Task<ActionResult<ApiKeyResponseDto>> GenerateApiKey([FromBody] CreateApiKeyDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.ClientName))
            {
                return BadRequest(new { Message = "ClientName không được để trống." });
            }

            string currentUser = User?.Identity?.Name ?? "Admin";
            var result = await _authService.CreateApiKeyAsync(dto, currentUser);
            return Ok(result);
        }

        /// <summary>
        /// Lấy danh sách tất cả API Keys
        /// </summary>
        [Authorize(Roles = $"{Roles.Admin}")]
        [HttpGet("api-key/list")]
        public async Task<ActionResult<List<ApiKeyResponseDto>>> GetAllApiKeys()
        {
            var result = await _authService.GetAllApiKeysAsync();
            return Ok(result);
        }

        /// <summary>
        /// Thu hồi/Vô hiệu hóa API Key
        /// </summary>
        [Authorize(Roles = $"{Roles.Admin}")]
        [HttpPost("api-key/revoke/{id}")]
        public async Task<IActionResult> RevokeApiKey(long id)
        {
            string currentUser = User?.Identity?.Name ?? "Admin";
            var success = await _authService.RevokeApiKeyAsync(id, currentUser);
            if (!success) return NotFound(new { Message = "Không tìm thấy API Key." });

            return Ok(new { Message = "Đã thu hồi API Key thành công." });
        }
    }
}
