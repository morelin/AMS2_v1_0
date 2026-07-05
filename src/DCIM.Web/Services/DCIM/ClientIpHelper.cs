// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using System.Net;

namespace DCIM.Api.Services;

public static class ClientIpHelper
{
    public static string GetExecuteIp(HttpContext context)
    {
        var forwarded = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(forwarded)) return forwarded.Split(',')[0].Trim();
        var realIp = context.Request.Headers["X-Real-IP"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(realIp)) return realIp.Trim();
        return context.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? IPAddress.Loopback.ToString();
    }
}
