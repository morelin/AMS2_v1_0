// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using Microsoft.AspNetCore.Mvc;

namespace IAM.Api.Controllers;

[ApiController]
[Route("api/menu")]
public class MenuController : ControllerBase
{
    [HttpGet("by-guid")]
    public IActionResult GetMenuByGuid(string guid)
    {
        // Menu 英文功能名稱固定對應網站根目錄資料夾名稱，IIS 發佈後可由 URL 直接開啟。
        return Ok(
            new
            {
                Guid = guid,
                Menus =
                    new[]
                    {
                        new
                        {
                            Title = "資訊資產系統",
                            Items =
                                new[]
                                {
                                    new { Name = "InfoAsset（資訊資產系統）", EnglishName = "InfoAsset", Url = "/InfoAsset", JsAction = "" },
                                    new { Name = "LoginAudit（登入紀錄查詢）", EnglishName = "LoginAudit", Url = "/LoginAudit", JsAction = "" }
                                }
                        },
                        new
                        {
                            Title = "機櫃營運系統",
                            Items =
                                new[]
                                {
                                    new { Name = "RackOperation（機房維運系統）", EnglishName = "RackOperation", Url = "/RackOperation", JsAction = "" },
                                    new { Name = "Workflow（設備進出申請）", EnglishName = "Workflow", Url = "/Workflow", JsAction = "" }
                                }
                        },
                        new
                        {
                            Title = "系統管理",
                            Items =
                                new[]
                                {
                                    new { Name = "SystemAdmin（Menu角色權限設定）", EnglishName = "SystemAdmin", Url = "/SystemAdmin", JsAction = "" },
                                    new { Name = "SwaggerAPI（後端API文件）", EnglishName = "SwaggerAPI", Url = "/SwaggerAPI", JsAction = "" },
                                    new { Name = "Organization（組織圖）", EnglishName = "Organization", Url = "#", JsAction = "openOrgModal()" }
                                }
                        }
                    }
            });
    }
}
