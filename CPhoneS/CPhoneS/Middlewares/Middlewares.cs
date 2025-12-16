using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CPhoneS.Middlewares
{
    public class WafMiddleware
    {
        private readonly RequestDelegate _next;

        // Lưu thông tin số lần đăng nhập sai theo IP (mô phỏng)
        private static ConcurrentDictionary<string, (int Count, DateTime FirstSeen)> _failedByIp = new();

        // Một danh sách IP mock để demo blacklist
        private static readonly string[] Blacklist = new[] { "192.168.1.10", "10.0.0.5" };

        // Giới hạn
        private const int MaxFailed = 5;
        private static readonly TimeSpan LockWindow = TimeSpan.FromMinutes(10);

        public WafMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            string ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            // 1) Block IP trong blacklist (mô phỏng)
            if (Blacklist.Contains(ip))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsync("Truy cập bị chặn bởi WAF (IP trong blacklist).");
                return;
            }

            // 2) Kiểm tra SQLi / XSS cơ bản trên QueryString và Path
            // (Lưu ý: regex rất thô. Chỉ phục vụ mục đích demo)
            string requestPart = context.Request.Path + context.Request.QueryString;
            if (IsSqlInjection(requestPart) || IsXss(requestPart))
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.Response.WriteAsync("Yêu cầu bị chặn bởi WAF (phát hiện SQLi/XSS).");
                return;
            }

            // 3) Nếu không bị chặn, tiếp tục pipeline
            await _next(context);
        }

        private bool IsSqlInjection(string input)
        {
            if (string.IsNullOrEmpty(input)) return false;
            // Các pattern cơ bản: '--', ' or ', 'union', 'select', ';--', trên query
            var pattern = @"(\bselect\b|\bunion\b|\binsert\b|\bdelete\b|\bdrop\b|(\-\-)|(\;)|(\')|(\%27))";
            return Regex.IsMatch(input, pattern, RegexOptions.IgnoreCase);
        }

        private bool IsXss(string input)
        {
            if (string.IsNullOrEmpty(input)) return false;
            // Tìm <script> hoặc onerror/onload= kiểu attribute
            var pattern = @"(<\s*script\b)|((onerror|onload)\s*=)";
            return Regex.IsMatch(input, pattern, RegexOptions.IgnoreCase);
        }

        // --- Các helper tĩnh để controller dùng để track failed-login theo IP ---
        public static bool IsIpLocked(string ip)
        {
            if (string.IsNullOrEmpty(ip)) return false;
            if (_failedByIp.TryGetValue(ip, out var info))
            {
                if (info.Count >= MaxFailed && DateTime.UtcNow - info.FirstSeen < LockWindow)
                    return true;
            }
            return false;
        }

        public static void RecordFailedLogin(string ip)
        {
            if (string.IsNullOrEmpty(ip)) return;
            _failedByIp.AddOrUpdate(ip,
                (1, DateTime.UtcNow),
                (key, old) =>
                {
                    // Nếu quá window thì reset
                    if (DateTime.UtcNow - old.FirstSeen > LockWindow) return (1, DateTime.UtcNow);
                    return (old.Count + 1, old.FirstSeen);
                });
        }

        public static void ResetFailedLogin(string ip)
        {
            if (string.IsNullOrEmpty(ip)) return;
            _failedByIp.TryRemove(ip, out _);
        }
    }

    // Extension method để dễ gọi trong Program.cs
    public static class WafMiddlewareExtensions
    {
        public static IApplicationBuilder UseWaf(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<WafMiddleware>();
        }
    }
}
