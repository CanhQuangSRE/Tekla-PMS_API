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
    public class IfcExportController
    {
        private readonly ITeklaService _teklaService;

        public IfcExportController()
        {
            _teklaService = new TeklaService();
        }

        public void HandleRequest(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;
            string path = request.Url.AbsolutePath.ToLower();

            object responseData = null;

            if (path == "/api/ifc/export" && request.HttpMethod == "POST")
            {
                using (var reader = new StreamReader(request.InputStream, request.ContentEncoding))
                {
                    string body = reader.ReadToEnd();
                    var dto = JsonConvert.DeserializeObject<IfcExportRequestDto>(body) ?? new IfcExportRequestDto();
                    responseData = _teklaService.ExportIfc(dto);
                }
            }
            else if (path == "/api/ifc/colors" && request.HttpMethod == "GET")
            {
                responseData = _teklaService.GetColorSettings();
            }
            else
            {
                response.StatusCode = (int)HttpStatusCode.NotFound;
                responseData = new { Message = "Endpoint not found on Agent" };
            }

            string json = JsonConvert.SerializeObject(responseData);
            byte[] buffer = Encoding.UTF8.GetBytes(json);

            response.ContentType = "application/json";
            response.ContentLength64 = buffer.Length;
            response.OutputStream.Write(buffer, 0, buffer.Length);
            response.OutputStream.Close();
        }
    }
}
