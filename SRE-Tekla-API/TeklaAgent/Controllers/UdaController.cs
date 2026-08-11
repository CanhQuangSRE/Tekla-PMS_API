using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using TeklaAgent.DTOs;
using TeklaAgent.Services;

namespace TeklaAgent.Controllers
{
    public class UdaController
    {
        private readonly ITeklaService _teklaService;

        public UdaController()
        {
            _teklaService = new TeklaService();
        }

        public void HandleRequest(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;
            string path = request.Url.AbsolutePath.ToLower();

            object responseData = null;

            if (path == "/api/uda/get-by-tab" && request.HttpMethod == "POST")
            {
                using (var reader = new StreamReader(request.InputStream, request.ContentEncoding))
                {
                    string body = reader.ReadToEnd();
                    var dto = JsonConvert.DeserializeObject<GetUdaRequestDto>(body) ?? new GetUdaRequestDto();
                    responseData = _teklaService.GetUdaByTab(dto);
                }
            }
            // Route 1: Lấy danh sách Beam 
            else if (path == "/api/uda/get-beams" && (request.HttpMethod == "GET" || request.HttpMethod == "POST"))
            {
                responseData = _teklaService.GetSimpleBeams();
            }
            // Route 2: Lấy UDAs động cho 1 Part cụ thể
            else if (path == "/api/uda/get-part-udas" && request.HttpMethod == "POST")
            {
                string body = ReadRequestBody(request);
                var reqDto = Newtonsoft.Json.JsonConvert.DeserializeObject<GetPartUdaRequestDto>(body);
                responseData = _teklaService.GetDynamicUdasForPart(reqDto);
            }
            // Route 3 : Ghi UDA ngược lại Tekla Model
            else if (path == "/api/uda/set-part-udas" && request.HttpMethod == "POST")
            {
                string body = ReadRequestBody(request);
                var reqDto = JsonConvert.DeserializeObject<SetPartUdaRequestDto>(body);
                responseData = _teklaService.SetDynamicUdasForPart(reqDto);
            }
            // Route 4 : Set thông tin dự án toàn cục (ProjectCode, FacilityCode) trong Tekla Model
            else if (path == "/api/uda/set-global-project-info" && request.HttpMethod == "POST")
            {
                string body = ReadRequestBody(request);
                var reqDto = JsonConvert.DeserializeObject<SetGlobalProjectInfoRequestDto>(body);
                responseData = _teklaService.SetGlobalProjectInfo(reqDto);
            }
            // Route 5 : Xóa các Part khỏi Tekla Model
            else if (path == "/api/uda/delete-parts" && request.HttpMethod == "POST")
            {
                string body = ReadRequestBody(request);
                var reqDto = JsonConvert.DeserializeObject<DeletePartsRequestDto>(body);
                responseData = _teklaService.DeletePartsFromModel(reqDto);
            }
            // Route 6 : Cập nhật màu sắc cho các Part trong Tekla Model
            else if (path == "/api/uda/update-color" && request.HttpMethod == "POST")
            {
                string body = ReadRequestBody(request);
                var reqDto = JsonConvert.DeserializeObject<UpdateColorRequestDto>(body);
                responseData = _teklaService.UpdatePartsColor(reqDto);
            }
            // Route 7 : Cập nhật Bulk UDA cho nhiều Part trong Tekla Model
            else if (path == "/api/uda/set-bulk-part-udas" && request.HttpMethod == "POST")
            {
                string body = ReadRequestBody(request);
                var reqDto = JsonConvert.DeserializeObject<SetBulkPartUdaRequestDto>(body);
                responseData = _teklaService.SetBulkPartUdas(reqDto);
            }
            else
            {
                response.StatusCode = (int)HttpStatusCode.NotFound;
                responseData = new { Message = "Endpoint UDA not found on Agent" };
            }

            string json = JsonConvert.SerializeObject(responseData);
            byte[] buffer = Encoding.UTF8.GetBytes(json);

            response.ContentType = "application/json";
            response.ContentLength64 = buffer.Length;
            response.OutputStream.Write(buffer, 0, buffer.Length);
            response.OutputStream.Close();
        }

        private string ReadRequestBody(HttpListenerRequest request)
        {
            if (!request.HasEntityBody) return string.Empty;

            using (var reader = new StreamReader(request.InputStream, request.ContentEncoding ?? Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }
    }
}
