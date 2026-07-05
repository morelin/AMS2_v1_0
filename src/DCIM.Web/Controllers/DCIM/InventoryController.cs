// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using DCIM.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DCIM.Api.Controllers;

[ApiController]
[Route("api/inventory")]
public sealed class InventoryController : ControllerBase
{
    private readonly IRackService _rackService;
    private readonly IInventoryExcelService _excelService;
    private readonly IFileLogService _log;

    public InventoryController(IRackService rackService, IInventoryExcelService excelService, IFileLogService log)
    {
        _rackService = rackService;
        _excelService = excelService;
        _log = log;
    }

    [HttpGet("excel")]
    public IActionResult ExportExcel()
    {
        var bytes = _excelService.BuildRackInventoryWorkbook(_rackService.GetRacks(), _rackService.GetDevice);
        _log.WriteUserLog(HttpContext, "生成Excel盤點表");
        var fileName = $"DCIM_機房盤點表_{DateTime.Now:yyyyMMddHHmmss}.xlsx";
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }
}
