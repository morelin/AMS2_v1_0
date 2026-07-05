// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using Microsoft.AspNetCore.Mvc;

namespace AMS.Web.Controllers;

public class MainController : Controller
{
    public IActionResult MenuRoleAdmin() => View();
    public IActionResult LoginRecordQuery() => View();
    public IActionResult SysConfig() => View();
}
