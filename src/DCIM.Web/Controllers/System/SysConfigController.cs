// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using AMS.Web.Services.System;
using Microsoft.AspNetCore.Mvc;

namespace AMS.Web.Controllers.System;

[ApiController]
[Route("api/sysconfig")]
public sealed class SysConfigController : ControllerBase
{
    private readonly SysConfigService _service;

    public SysConfigController(SysConfigService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Get()
    {
        var data = _service.ReadAll();
        return Ok(new
        {
            ConfigPath = _service.ConfigPath,
            NeedLogin = data.GetValueOrDefault("needLogin", "true"),
            SystemUrl = data.GetValueOrDefault("SystemUrl", ""),
            LoginLogPath = data.GetValueOrDefault("LoginLogPath", @"C:\AMS2Log\IAMGateway"),
            AdApiUrl = data.GetValueOrDefault("AdApiUrl", "/api/authstage/ad"),
            SmartCardApiUrl = data.GetValueOrDefault("SmartCardApiUrl", "/api/authstage/smartcard")
        });
    }

    [HttpPost]
    public IActionResult Save([FromBody] Dictionary<string, string> request)
    {
        _service.SaveAll(request);
        return Get();
    }
}
