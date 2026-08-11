using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SRE_Tekla_API.DTOs;
using SRE_Tekla_API.Interface;

namespace SRE_Tekla_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = "ApiKey")]
    public class PmsSyncController : ControllerBase
    {
        private readonly ITeklaSyncService _teklaSyncService;

        public PmsSyncController(ITeklaSyncService teklaSyncService)
        {
            _teklaSyncService = teklaSyncService;
        }

        /// <summary>
        /// 1. API cho Cutting - Piecemark: Cập nhật kết quả kiểm tra cắt thép
        /// </summary>
        [HttpPost("sync-cutting")]
        public async Task<ActionResult<PmsSyncResponseDto>> SyncCutting([FromBody] PmsCuttingSyncRequestDto dto)
        {
            if (dto == null || dto.Piecemarks == null || dto.Piecemarks.Count == 0)
            {
                return BadRequest(new PmsSyncResponseDto { Success = false, Message = "Danh sách Piecemarks không được để trống." });
            }

            string updatedBy = User?.Identity?.Name ?? "PMS_Cutting_System";
            var result = await _teklaSyncService.SyncCuttingPiecemarkAsync(dto, updatedBy);
            return Ok(result);
        }

        /// <summary>
        /// 2. API cho Fitup, NDT: Cập nhật kết quả Fitup & kiểm định NDT mối hàn
        /// </summary>
        [HttpPost("sync-fitup-ndt")]
        public async Task<ActionResult<PmsSyncResponseDto>> SyncFitupNdt([FromBody] PmsJointSyncRequestDto dto)
        {
            if (dto == null || dto.Joints == null || dto.Joints.Count == 0)
            {
                return BadRequest(new PmsSyncResponseDto { Success = false, Message = "Danh sách Joints không được để trống." });
            }

            string updatedBy = User?.Identity?.Name ?? "PMS_NDT_System";
            var result = await _teklaSyncService.SyncFitupNdtJointAsync(dto, updatedBy);
            return Ok(result);
        }
    }
}
