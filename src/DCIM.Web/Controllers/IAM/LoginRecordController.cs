// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using IAM.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace IAM.Api.Controllers;

[ApiController]
[Route("api/logins")]
public class LoginRecordController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public LoginRecordController(
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        _configuration = configuration;
        _environment = environment;
    }

    [HttpGet("query")]
    public IActionResult Query(
        string userName = "",
        string loginDate = "",
        int page = 1,
        int pageSize = 15)
    {
        var db = new IamDb(_configuration, _environment);
        var result = db.QueryLoginRecords(userName, loginDate, page, pageSize);

        return Ok(new
        {
            SourceMode = db.LastMode,
            Rows = result.Rows,
            TotalCount = result.TotalCount,
            Page = result.Page,
            PageSize = result.PageSize,
            TotalPages = result.TotalPages
        });
    }
}
