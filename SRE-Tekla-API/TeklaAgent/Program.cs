using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Tekla.Structures.Model;
using TeklaAgent.Controllers;

namespace TeklaAgent
{
    internal class Program
    {
        private static readonly string Prefix = "http://localhost:8080/";

        //static void Main(string[] args)
        //{
        //    Console.Title = "Tekla Agent (.NET 4.8) - Bridge Server";
        //    HttpListener listener = new HttpListener();
        //    listener.Prefixes.Add(Prefix);
        //    listener.Start();

        //    Console.WriteLine("===================================================");
        //    Console.WriteLine($"[Tekla Agent] Running at: {Prefix}");
        //    Console.WriteLine("===================================================");

        //    var ifcController = new IfcExportController();
        //    var udaController = new UdaController(); // <-- Khởi tạo UdaController

        //    while (true)
        //    {
        //        try
        //        {
        //            HttpListenerContext context = listener.GetContext();
        //            string path = context.Request.Url.AbsolutePath.ToLower();

        //            // Route điều hướng Request
        //            if (path.StartsWith("/api/ifc"))
        //            {
        //                ifcController.HandleRequest(context);
        //            }
        //            else if (path.StartsWith("/api/uda")) // <-- Thêm nhánh Route cho UDA
        //            {
        //                udaController.HandleRequest(context);
        //            }
        //            else
        //            {
        //                // Endpoint Test Connection mặc định
        //                string json = "{\"isConnected\": true, \"message\": \"Tekla Agent Active\"}";
        //                byte[] buffer = System.Text.Encoding.UTF8.GetBytes(json);
        //                context.Response.ContentType = "application/json";
        //                context.Response.OutputStream.Write(buffer, 0, buffer.Length);
        //                context.Response.OutputStream.Close();
        //            }
        //        }
        //        catch (Exception ex)
        //        {
        //            Console.WriteLine($"[ Agent Error]: {ex.Message}");
        //        }
        //    }
        //}
        static void Main(string[] args)
        {
            Console.Title = "Tekla Agent (.NET 4.8) - Bridge Server";
            HttpListener listener = new HttpListener();
            listener.Prefixes.Add(Prefix);
            listener.Start();

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("===================================================");
            Console.WriteLine($"[Tekla Agent] Running at: {Prefix}");
            Console.WriteLine($"[System Time] {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            Console.WriteLine("===================================================");
            Console.ResetColor();

            var ifcController = new IfcExportController();
            var udaController = new UdaController();

            while (true)
            {
                try
                {
                    HttpListenerContext context = listener.GetContext();

                    // Đo thời gian thực thi của Request
                    Stopwatch stopwatch = Stopwatch.StartNew();

                    string httpMethod = context.Request.HttpMethod; // GET, POST, DELETE...
                    string path = context.Request.Url.AbsolutePath.ToLower();
                    string clientIp = context.Request.RemoteEndPoint?.Address.ToString() ?? "Unknown";

                    // Điều hướng Request tới Controller tương ứng
                    if (path.StartsWith("/api/ifc"))
                    {
                        ifcController.HandleRequest(context);
                    }
                    else if (path.StartsWith("/api/uda"))
                    {
                        udaController.HandleRequest(context);
                    }
                    else
                    {
                        // Endpoint Test Connection mặc định
                        string json = "{\"isConnected\": true, \"message\": \"Tekla Agent Active\"}";
                        byte[] buffer = System.Text.Encoding.UTF8.GetBytes(json);
                        context.Response.ContentType = "application/json";
                        context.Response.StatusCode = 200;
                        context.Response.OutputStream.Write(buffer, 0, buffer.Length);
                        context.Response.OutputStream.Close();
                    }

                    stopwatch.Stop();

                    // Ghi Log trên Terminal Console
                    LogRequest(httpMethod, path, context.Response.StatusCode, stopwatch.ElapsedMilliseconds, clientIp);
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [ERROR] Exception: {ex.Message}");
                    Console.ResetColor();
                }
            }
        }

        /// <summary>
        /// Hàm helper in log có màu sắc trực quan trên Terminal Console
        /// </summary>
        private static void LogRequest(string method, string path, int statusCode, long elapsedMs, string clientIp)
        {
            string timeStamp = DateTime.Now.ToString("HH:mm:ss");

            // Chọn màu theo HTTP Status Code
            ConsoleColor statusColor;
            if (statusCode >= 200 && statusCode < 300)
                statusColor = ConsoleColor.Green;       // 2xx Success: Xanh lá
            else if (statusCode >= 400 && statusCode < 500)
                statusColor = ConsoleColor.Yellow;      // 4xx Client Error: Vàng
            else
                statusColor = ConsoleColor.Red;         // 5xx Server Error: Đỏ

            Console.Write($"[{timeStamp}] ");

            // In HTTP Method màu Cyan
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write($"{method,-6} ");

            // In Path Endpoint màu Trắng
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write($"{path,-35} ");

            // In Status Code có màu
            Console.ForegroundColor = statusColor;
            Console.Write($"[{statusCode}] ");

            // In Thời gian xử lý
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"({elapsedMs} ms) - IP: {clientIp}");

            Console.ResetColor();
        }
    }
}
