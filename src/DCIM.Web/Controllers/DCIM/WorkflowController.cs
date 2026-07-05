// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using DCIM.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DCIM.Api.Controllers;

[ApiController]
[Route("api/workflow")]
public sealed class WorkflowController : ControllerBase
{
    private readonly IWorkflowService _workflow;
    private readonly IFileLogService _log;
    public WorkflowController(IWorkflowService workflow, IFileLogService log)
    {
        _workflow = workflow;
        _log = log;
    }

    [HttpGet("current/{rackNo}")]
    public IActionResult Current(string rackNo)
    {
        var ip = ClientIpHelper.GetExecuteIp(HttpContext);
        _log.WriteUser("INFO", $"查詢目前流程 RackNo={rackNo}", ip);
        return Ok(_workflow.GetCurrent(rackNo));
    }

    [HttpGet("queue")]
    public IActionResult Queue([FromQuery] DateOnly? date = null)
    {
        var ip = ClientIpHelper.GetExecuteIp(HttpContext);
        _log.WriteUser("INFO", $"查詢本日進出機房申請排單 Date={date?.ToString("yyyy-MM-dd") ?? "Today"}", ip);
        return Ok(_workflow.GetQueue(date));
    }

    [HttpGet("applications")]
    public IActionResult Applications([FromQuery] string? applicant = null, [FromQuery] string? custodian = null, [FromQuery] DateOnly? date = null)
    {
        var ip = ClientIpHelper.GetExecuteIp(HttpContext);
        _log.WriteUser("INFO", $"查詢申請單 Applicant={applicant} Custodian={custodian} Date={date?.ToString("yyyy-MM-dd") ?? "All"}", ip);
        return Ok(_workflow.SearchApplications(applicant, custodian, date));
    }
}
