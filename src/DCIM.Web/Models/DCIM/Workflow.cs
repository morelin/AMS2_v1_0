// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
namespace DCIM.Api.Models;

public sealed class Workflow
{
    public string Id { get; set; } = string.Empty;
    public string RackNo { get; set; } = string.Empty;
    public int StepNo { get; set; }
    public string StepName { get; set; } = string.Empty;
    public string Applicant { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}
