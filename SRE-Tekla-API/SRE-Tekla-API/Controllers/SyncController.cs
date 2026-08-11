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
    public class SyncController : ControllerBase
    {
        private readonly ITeklaSyncService _syncService;
        private readonly ITeklaService _teklaService;

        public SyncController(ITeklaSyncService syncService, ITeklaService teklaService)
        {
            _syncService = syncService;
            _teklaService = teklaService;
        }

        /// <summary>
        /// Đồng bộ dữ liệu từ Tekla Model hiện tại vào Database (Tekla_PieceMarkData & Tekla_JointData)
        /// </summary>
        [HttpPost("sync-model-to-db")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.User}")]
        public async Task<IActionResult> SyncModelToDb([FromBody] SyncModelRequestDto request)
        {
            if (string.IsNullOrEmpty(request.InpFilePath))
            {
                return BadRequest("Thiếu đường dẫn file objects.inp");
            }

            string currentUser = User?.Identity?.Name ?? "SystemUser";

            var result = await _syncService.SyncTeklaModelToDbAsync(request, currentUser);
            return Ok(result);
        }

        #region Đồng bộ dữ liệu từ PMS vào Database
        /// <summary>
        /// Đồng bộ dữ liệu từ PMS vào Database VÀ Ghi trực tiếp lên Tekla 3D Model
        /// </summary>
        //[HttpPost("push-to-tekla")]
        //[Authorize(Roles = $"{Roles.Admin},{Roles.User}")]
        //public async Task<IActionResult> PushDataToTekla([FromBody] UpdateUdaFromPmsDto dto)
        //{
        //    if (string.IsNullOrEmpty(dto.TeklaObjectID) && (!dto.TeklaPartID.HasValue || dto.TeklaPartID == 0))
        //    {
        //        return BadRequest(new { Message = "Cần truyền TeklaObjectID (GUID) hoặc TeklaPartID để xác định đối tượng." });
        //    }

        //    try
        //    {
        //        string currentUser = User?.Identity?.Name ?? "PMS_User";
        //        var success = await _syncService.PushPmsDataToDbAndTeklaAsync(dto, currentUser);

        //        if (!success)
        //            return NotFound(new { Message = "Không tìm thấy đối tượng tương ứng trong Database." });

        //        return Ok(new { Message = "Cập nhật dữ liệu vào Database và Tekla Model thành công!" });
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, new { Message = ex.Message });
        //    }
        //}
        #endregion

        /// <summary>
        /// Cập nhật ProjectCode và FacilityCode cho TOÀN BỘ đối tượng trong Tekla Model và Database
        /// </summary>
        [HttpPost("set-global-project-info")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.User}")]
        public async Task<IActionResult> SetGlobalProjectInfo([FromBody] SetGlobalProjectInfoRequestDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.ProjectCode) && string.IsNullOrWhiteSpace(dto.FacilityCode))
            {
                return BadRequest(new { Message = "Cần truyền ít nhất ProjectCode hoặc FacilityCode." });
            }

            string currentUser = User?.Identity?.Name ?? "SystemUser";
            var result = await _syncService.SetGlobalProjectInfoAndDbAsync(dto, currentUser);

            if (!result.Success)
            {
                return StatusCode(500, result);
            }

            return Ok(result);
        }

        #region  Xóa tất cả các Part/Bản ghi có ProjectCode và FacilityCode bị trống
        /// <summary>
        /// Xóa tất cả các Part/Bản ghi có ProjectCode và FacilityCode bị trống
        /// </summary>
        //[HttpDelete("delete-empty-code-parts")]
        //public async Task<IActionResult> DeleteEmptyCodeParts([FromBody] DeleteEmptyCodePartsRequestDto dto)
        //{
        //    var result = await _syncService.DeleteEmptyCodePartsAsync(dto);
        //    return Ok(result);
        //}
        #endregion

        #region
        /// <summary>
        /// Cập nhật màu sắc (Class) cho danh sách cấu kiện trên Tekla Model
        /// </summary>
        [HttpPost("update-parts-color")]
        public async Task<IActionResult> UpdatePartsColor([FromBody] UpdatePartsColorApiRequestDto dto)
        {
            var result = await _syncService.UpdatePartsColorAsync(dto);
            return Ok(result);
        }
        #endregion
    }
}
