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
    public class UdaController : ControllerBase
    {

        private readonly ITeklaService _teklaService;

        public UdaController(ITeklaService teklaService)
        {
            _teklaService = teklaService;
        }

        /// <summary>
        /// Truyền vào tabName để lấy danh sách thuộc tính UDA từ file objects.inp
        /// </summary>
        [HttpPost("get-by-tab")]
        [Authorize(AuthenticationSchemes = "Bearer,ApiKey")] // Chấp nhận cả Token JWT và X-API-KEY Header
        public async Task<ActionResult<UdaTabResponseDto>> GetUdaByTab([FromBody] GetUdaRequestDto request)
        {
            if (string.IsNullOrWhiteSpace(request.TabName))
            {
                return BadRequest(new { Message = "TabName không được để trống." });
            }

            var result = await _teklaService.GetUdaByTabAsync(request);
            if (result == null)
            {
                return NotFound(new { Message = $"Không tìm thấy Tab '{request.TabName}' hoặc Agent gặp lỗi." });
            }

            return Ok(result);
        }

        /// <summary>
        /// API 1: Lấy danh sách tất cả Beam trong Model
        /// </summary>
        [HttpGet("get-beams")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.User}")]
        public async Task<ActionResult<List<BeamSimpleDto>>> GetBeams()
        {
            var result = await _teklaService.GetSimpleBeamsAsync();
            return Ok(result);
        }

        /// <summary>
        /// API 2: Lấy thông tin UDA động của 1 Part cụ thể (giống WinForms LoadUdaData)
        /// </summary>
        [HttpPost("get-part-udas")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.User}")]
        public async Task<ActionResult<PartDynamicUdaResponseDto>> GetPartUdas([FromBody] GetPartUdaRequestDto request)
        {
            var result = await _teklaService.GetPartUdasAsync(request);
            if (result == null) return NotFound("Không tìm thấy dữ liệu UDA cho PartId yêu cầu.");
            return Ok(result);
        }
    }
}
