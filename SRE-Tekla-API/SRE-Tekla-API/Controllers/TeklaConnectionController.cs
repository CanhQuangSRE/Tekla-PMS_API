using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SRE_Tekla_API.DTOs;
using SRE_Tekla_API.Interface;

namespace SRE_Tekla_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TeklaConnectionController : ControllerBase
    {
        private readonly ITeklaService _teklaService;

        public TeklaConnectionController(ITeklaService teklaService)
        {
            _teklaService = teklaService;
        }

        /// <summary>
        /// API Kiểm Tra Kết Nối Tới Tekla Structures
        /// GET: api/TeklaConnection/test
        /// </summary>
        [HttpGet("test")]
        public async Task<ActionResult<ConnectionStatusDto>> TestConnection()
        {
            var result = await _teklaService.TestConnectionAsync();

            if (!result.IsConnected)
            {
                // Trả về HTTP 503 (Service Unavailable) hoặc 200 kèm trạng thái false
                return StatusCode(503, result);
            }

            return Ok(result);
        }
    }
}
