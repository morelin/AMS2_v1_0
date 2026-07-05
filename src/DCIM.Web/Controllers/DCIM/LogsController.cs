// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using DCIM.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DCIM.Api.Controllers;

[ApiController]
[Route("api/logs")]
public sealed class LogsController : ControllerBase
{
    private readonly IFileLogService _log;
    public LogsController(IFileLogService log) => _log = log;

    [HttpGet("{category}")]
    public IActionResult Recent(string category, int take = 100)
    {
        var ip = ClientIpHelper.GetExecuteIp(HttpContext);
        _log.WriteSys("INFO", $"讀取Log Dashboard Category={category}", ip);
        return Ok(_log.ReadRecent(category, take));
    }
}
