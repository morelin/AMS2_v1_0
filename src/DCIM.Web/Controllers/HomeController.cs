// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using Microsoft.AspNetCore.Mvc;

namespace AMS.Web.Controllers;

public class HomeController : Controller
{
    private readonly IConfiguration _configuration;

    public HomeController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public IActionResult Index()
    {
        // API 統一使用同站台相對路徑，IIS 發佈到 https://ims2.mnd.mil.tw 後不再依賴 固定 Port。
        ViewBag.ApiBaseUrl = string.Empty;

        // needLogin=false 時，首頁直接顯示 MenuBar 並略過 MFA 登入畫面。
        ViewBag.NeedLogin = GetNeedLogin();
        ViewBag.DefaultUserGuid = _configuration["SysConfig:defaultUserGuid"] ?? "9B35C0AE-DEMO-4711-ABCD-USER0001";
        ViewBag.DefaultUserName = _configuration["SysConfig:defaultUserName"] ?? "林美麗";
        ViewBag.DefaultDept = _configuration["SysConfig:defaultDept"] ?? "資訊室";

        return View();
    }

    public IActionResult Menu()
    {
        return View();
    }

    private bool GetNeedLogin()
    {
        var value =
            _configuration["SysConfig:needLogin"]
            ?? _configuration["SysConfig:NeedLogin"];

        return !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase);
    }
}
