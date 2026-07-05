// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using Microsoft.AspNetCore.Mvc;

namespace AMS.Web.Areas.DCIM.Controllers;

[Area("DCIM")]
[Route("DCIM")]
public sealed class HomeController : Controller
{
    private readonly IConfiguration _config;
    public HomeController(IConfiguration config) => _config = config;

    [HttpGet("")]
    [HttpGet("Index")]
    public IActionResult Index()
    {
        ViewBag.ApiBaseUrl = _config["ApiBaseUrl"] ?? "";
        ViewBag.Unit = "資訊維運部";
        ViewBag.UserName = Environment.UserName;
        return View();
    }
}
