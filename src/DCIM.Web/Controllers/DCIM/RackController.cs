// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using DCIM.Api.Models;
using DCIM.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DCIM.Api.Controllers;

[ApiController]
[Route("api/racks")]
public sealed class RackController : ControllerBase
{
    private readonly IRackService _rackService;
    private readonly IFileLogService _logService;

    public RackController(IRackService rackService, IFileLogService logService)
    {
        _rackService = rackService;
        _logService = logService;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<RackDto>> GetRacks()
    {
        _logService.WriteUserLog(HttpContext, "查詢第一層機房2D櫃位配置圖");
        return Ok(_rackService.GetRacks());
    }

    [HttpGet("{rackNo}")]
    public ActionResult<RackDto> GetRack(string rackNo)
    {
        _logService.WriteUserLog(HttpContext, $"查詢櫃位狀態：{rackNo}");
        return Ok(_rackService.GetRack(rackNo));
    }

    [HttpGet("{rackNo}/u/{u:int}")]
    public ActionResult<DeviceDto> GetDevice(string rackNo, int u)
    {
        _logService.WriteUserLog(HttpContext, $"查詢第二層42U設備：{rackNo}-U{u:00}");
        return Ok(_rackService.GetDevice(rackNo, u));
    }

    [HttpGet("{rackNo}/sysinfo")]
    public ActionResult<RackSysInfoDto> GetSysInfo(string rackNo)
    {
        return Ok(_rackService.GetSysInfo(rackNo));
    }

    [HttpPost("{rackNo}/sysinfo")]
    public ActionResult<RackSysInfoDto> SaveSysInfo(string rackNo, [FromBody] RackSysInfoSaveRequest request)
    {
        var user = HttpContext.User?.Identity?.Name ?? "API使用者";
        var ip = ClientIpHelper.GetExecuteIp(HttpContext);
        var saved = _rackService.SaveSysInfo(rackNo, request.SysInfo, user, ip);
        _logService.WriteUserLog(HttpContext, $"儲存第二層系統介紹：{rackNo}");
        return Ok(saved);
    }

    [HttpPost("{rackNo}/owner")]
    public ActionResult<RackSysInfoDto> SaveRackOwner(string rackNo, [FromBody] RackOwnerSaveRequest request)
    {
        var user = HttpContext.User?.Identity?.Name ?? "API使用者";
        var ip = ClientIpHelper.GetExecuteIp(HttpContext);
        var saved = _rackService.SaveRackOwner(rackNo, request.RackOwner, user, ip);
        _logService.WriteUserLog(HttpContext, $"儲存櫃位保管人：{rackNo}");
        return Ok(saved);
    }

    [HttpGet("{rackNo}/merge")]
    public ActionResult<RackMergeDto> GetMerge(string rackNo)
    {
        return Ok(_rackService.GetMergeSettings(rackNo));
    }

    [HttpPost("{rackNo}/merge")]
    public ActionResult<RackMergeDto> SaveMerge(string rackNo, [FromBody] RackMergeSaveRequest request)
    {
        request.RackNo = rackNo;
        var user = HttpContext.User?.Identity?.Name ?? "API使用者";
        var ip = ClientIpHelper.GetExecuteIp(HttpContext);
        var saved = _rackService.SaveMergeSettings(request, user, ip);
        _logService.WriteUserLog(HttpContext, $"儲存機櫃伺服器合併設定：{rackNo}");
        return Ok(saved);
    }



    [HttpGet("{rackNo}/manual-status")]
    public ActionResult<IReadOnlyList<RackManualStatusDto>> GetManualStatuses(string rackNo)
    {
        return Ok(_rackService.GetManualStatuses(rackNo));
    }

    [HttpPost("{rackNo}/manual-status")]
    public ActionResult<RackManualStatusDto> SaveManualStatus(string rackNo, [FromBody] RackManualStatusSaveRequest request)
    {
        request.RackNo = rackNo;
        var user = HttpContext.User?.Identity?.Name ?? "API使用者";
        var ip = ClientIpHelper.GetExecuteIp(HttpContext);
        var saved = _rackService.SaveManualStatus(request, user, ip);
        _logService.WriteUserLog(HttpContext, $"儲存第二層手動狀態：{rackNo}-U{request.U:00}={request.Status}, Manual={request.IsManual}");
        return Ok(saved);
    }

    [HttpGet("map-config")]
    public ActionResult<MapConfigDto> GetMapConfig()
    {
        return Ok(_rackService.GetMapConfig());
    }

    [HttpPost("save-layout")]
    public ActionResult<object> SaveLayout([FromBody] RackLayoutSaveRequest request)
    {
        var user = HttpContext.User?.Identity?.Name ?? "API使用者";
        var ip = ClientIpHelper.GetExecuteIp(HttpContext);
        var positions = _rackService.SavePositions(request.Positions, user, ip);
        var map = _rackService.SaveMapConfig(new MapConfigDto { MapName = request.MapName, ImagePath = request.ImagePath, ScaleRatio = request.ScaleRatio }, user, ip);
        _logService.WriteUserLog(HttpContext, $"儲存WebGIS 2D櫃位定位與底圖比例尺，共{positions.Count}筆，比例尺{map.ScaleRatio}");
        return Ok(new { positions, map });
    }

    [HttpPost("positions")]
    public ActionResult<IReadOnlyList<RackPositionDto>> SavePositions([FromBody] RackPositionSaveRequest request)
    {
        var user = HttpContext.User?.Identity?.Name ?? "API使用者";
        var ip = ClientIpHelper.GetExecuteIp(HttpContext);
        var saved = _rackService.SavePositions(request.Positions, user, ip);
        _logService.WriteUserLog(HttpContext, $"儲存WebGIS 2D櫃位定位座標，共{saved.Count}筆");
        return Ok(saved);
    }

    [HttpGet("search")]
    public ActionResult<RackSearchResultDto> Search([FromQuery] string? rackNo, [FromQuery] string? assetNo)
    {
        _logService.WriteUserLog(HttpContext, $"雙條件查詢：機櫃={rackNo}，財產編號={assetNo}");
        return Ok(_rackService.Search(rackNo, assetNo));
    }
}
