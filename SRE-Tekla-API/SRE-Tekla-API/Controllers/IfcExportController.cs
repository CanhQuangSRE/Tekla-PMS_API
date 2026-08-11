using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SRE_Tekla_API.DTOs;
using Microsoft.AspNetCore.Authorization;
using SRE_Tekla_API.Constants;
using SRE_Tekla_API.Interface;

namespace SRE_Tekla_API.Controllers
{
    [Route("api/[controller]")]
    [Authorize] // <-- Yêu cầu phải có JWT Token hợp lệ mới được gọi Controller này
    [ApiController]
    public class IfcExportController : ControllerBase
    {
        private readonly ITeklaService _teklaService;

        public IfcExportController(ITeklaService teklaService)
        {
            _teklaService = teklaService;
        }

        /// <summary>
        /// Thực hiện xuất file IFC từ Tekla Model
        /// </summary>
        [HttpPost("export")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.User}")]
        public async Task<ActionResult<ExportResultDto>> ExportIfc([FromBody] IfcExportRequestDto request)
        {
            var result = await _teklaService.ExportIfcAsync(request);
            if (!result.Success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }

        /// <summary>
        /// Lấy danh sách Preset màu (.rep) hiện có
        /// </summary>
        [HttpGet("colors")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.User}")]
        public async Task<ActionResult<List<string>>> GetColorSettings()
        {
            var colors = await _teklaService.GetColorSettingsAsync();
            return Ok(colors);
        }
    }
}
