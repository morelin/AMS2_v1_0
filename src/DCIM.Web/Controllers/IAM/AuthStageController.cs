// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using IAM.Api.Models;
using IAM.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace IAM.Api.Controllers;

[ApiController]
[Route("api/authstage")]
[Route("api/Stage1-Stage2-Stage3")]
[Route("api/authstage-stage1-stage2-stage3")]
public class AuthStageController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public AuthStageController(
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        _configuration = configuration;
        _environment = environment;
    }

    [HttpOptions("")]
    [HttpOptions("verify-stage2-stage3")]
    [HttpOptions("verify")]
    public IActionResult Preflight() => Ok();

    [HttpPost("verify-stage2-stage3")]
    [HttpPost("")]
    [HttpPost("verify")]
    public IActionResult VerifyStage2AndStage3(
        [FromBody] AuthVerifyRequest request)
    {
        request ??= new AuthVerifyRequest();
        var adPassed =
            request.Account == "test123";

        var cardPassed =
            request.CardPassword == "123456";

        var userGuid =
            "9B35C0AE-DEMO-4711-ABCD-USER0001";

        var userName =
            "林美麗";

        var dept =
            "資訊室";

        var db =
            new IamDb(
                _configuration,
                _environment);

        var rawResponse =
            $"AD驗證={(adPassed ? "OK" : "FAIL")}；智慧卡驗證={(cardPassed ? "OK" : "FAIL")}；AD-API={db.AdApiUrl}；智慧卡-API={db.SmartCardApiUrl}；繁體中文不亂碼";

        db.SaveLogin(
            request.Account,
            userName,
            dept,
            adPassed,
            cardPassed,
            rawResponse);

        return Ok(
            new
            {
                Success = adPassed && cardPassed,
                AdPassed = adPassed,
                CardPassed = cardPassed,
                AdStatusText = adPassed
                    ? "AD登入驗證結果：通過"
                    : "AD登入驗證結果：未通過",
                CardStatusText = cardPassed
                    ? "智慧卡登入驗證結果：通過"
                    : "智慧卡登入驗證結果：未通過",
                EntryId = "CEID-v1-test123-gmail-com-DEMO",
                JwtToken = "DEMO.JWT.TOKEN",
                UserGuid = userGuid,
                Mail = "test123!!!@gmail.com",
                Dept = dept,
                CName = userName,
                SourceMode = db.LastMode,
                AdApiUrl = db.AdApiUrl,
                SmartCardApiUrl = db.SmartCardApiUrl,
                RawResponse = rawResponse,
                Message = adPassed && cardPassed
                    ? "登入驗證通過"
                    : "登入驗證未通過",
                VerifyTime = DateTime.Now
            });
    }
}
