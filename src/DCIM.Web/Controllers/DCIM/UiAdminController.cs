// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using DCIM.Api.Models;
using DCIM.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DCIM.Api.Controllers;

[ApiController]
[Route("api/ui-admin")]
public sealed class UiAdminController : ControllerBase
{
    private readonly IUiAdminService _ui;
    private readonly IFileLogService _log;

    public UiAdminController(IUiAdminService ui, IFileLogService log)
    {
        _ui = ui;
        _log = log;
    }

    [HttpGet("login-button")]
    public ActionResult<LoginButtonConfigDto> GetLoginButton() => Ok(_ui.GetLoginButton());

    [HttpPost("login-button")]
    public ActionResult<LoginButtonConfigDto> SaveLoginButton([FromBody] LoginButtonConfigSaveRequest request)
    {
        var saved = _ui.SaveLoginButton(request, ClientIpHelper.GetExecuteIp(HttpContext));
        _log.WriteUserLog(HttpContext, $"儲存登入按鈕樣式：{saved.ModifiedBy}");
        return Ok(saved);
    }

    [HttpGet("menus")]
    public ActionResult<IReadOnlyList<MenuApiUrlDto>> GetMenus() => Ok(_ui.GetMenus());

    [HttpPost("menus")]
    public ActionResult<MenuApiUrlDto> SaveMenu([FromBody] MenuApiUrlSaveRequest request)
    {
        var saved = _ui.SaveMenu(request, ClientIpHelper.GetExecuteIp(HttpContext));
        _log.WriteUserLog(HttpContext, $"儲存Menu-API-URL：{saved.MenuText}");
        return Ok(saved);
    }

    [HttpDelete("menus/{id:int}")]
    public IActionResult DeleteMenu(int id, [FromQuery] string? modifiedBy)
    {
        _ui.DeleteMenu(id, string.IsNullOrWhiteSpace(modifiedBy) ? "管理者" : modifiedBy, ClientIpHelper.GetExecuteIp(HttpContext));
        _log.WriteUserLog(HttpContext, $"刪除Menu-API-URL：{id}");
        return NoContent();
    }
}
