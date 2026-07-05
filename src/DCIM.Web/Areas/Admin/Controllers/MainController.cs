// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using Microsoft.AspNetCore.Mvc;

namespace AMS.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Route("Admin/Main")]
public class MainController : Controller
{
    [HttpGet("MenuRoleAdmin")]
    public IActionResult MenuRoleAdmin() => View();

    [HttpGet("LoginRecordQuery")]
    public IActionResult LoginRecordQuery() => View();

    [HttpGet("SysConfig")]
    public IActionResult SysConfig() => View();
}
