// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using Microsoft.AspNetCore.Mvc;

namespace IAM.Api.Controllers;

[ApiController]
[Route("api/org")]
public class OrgController : ControllerBase
{
    [HttpGet("getAllDepJobTitle")]
    public IActionResult GetAllDepJobTitle()
    {
        return Ok(
            new
            {
                DepUnits =
                    new[]
                    {
                        new { DepCode = "ROOT", DepName = "董事長室", ParentCode = "" },
                        new { DepCode = "ITD", DepName = "資訊處", ParentCode = "ROOT" },
                        new { DepCode = "ITR", DepName = "資訊室", ParentCode = "ITD" },
                        new { DepCode = "IDC", DepName = "機房維運科", ParentCode = "ITD" },
                        new { DepCode = "SEC", DepName = "資安維運科", ParentCode = "ITD" }
                    },
                Employees =
                    new[]
                    {
                        new { UserGuid = "9B35C0AE-DEMO-4711-ABCD-USER0001", UserName = "林美麗", DepCode = "ITR", JobTitle = "系統管理員" },
                        new { UserGuid = "GUID-DCIM-USER-0002", UserName = "王小明", DepCode = "IDC", JobTitle = "機房管理員" },
                        new { UserGuid = "GUID-SEC-USER-0003", UserName = "陳資安", DepCode = "SEC", JobTitle = "資安工程師" }
                    }
            });
    }
}
