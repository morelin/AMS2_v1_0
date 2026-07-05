// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
namespace DCIM.Api.Models;

public sealed class WorkflowDto
{
    public string Id { get; set; } = string.Empty;
    public string RackNo { get; set; } = string.Empty;
    public int StepNo { get; set; }
    public string StepName { get; set; } = string.Empty;
    public string Applicant { get; set; } = string.Empty;
    public string Custodian { get; set; } = string.Empty;
    public string ApplyDate { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string ReviewStatus { get; set; } = string.Empty; // Approved / Pending / Rejected
    public int ReviewStep { get; set; }
    public string ReviewText { get; set; } = string.Empty;
    public string Remark { get; set; } = string.Empty;
    public string PdfUrl { get; set; } = string.Empty;
    public string UpdatedAt { get; set; } = string.Empty;

    public static WorkflowDto Demo(string rackNo = "R01") => new()
    {
        Id = "WF-DEMO-0001",
        RackNo = rackNo,
        StepNo = 1,
        StepName = "櫃位審核",
        Applicant = "DemoUser / 資料中心-機房管理科",
        Custodian = "王小明",
        ApplyDate = DateTime.Today.ToString("yyyy-MM-dd"),
        DeviceName = "Demo測試伺服器",
        Status = "更新在途中",
        ReviewStatus = "Pending",
        ReviewStep = 1,
        ReviewText = "審查中；第1關「櫃位審核」待審中",
        Remark = "Demo 測試流程，等待櫃位管理員審查。",
        PdfUrl = "/attachments/apply-form-demo.pdf",
        UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
    };

    public static WorkflowDto FromEntity(Workflow workflow)
    {
        var reviewStatus = workflow.Status switch
        {
            "正常" => "Approved",
            "待更新" => "Rejected",
            _ => "Pending"
        };
        var reviewText = reviewStatus switch
        {
            "Approved" => "已通過",
            "Rejected" => $"已駁回；在第{workflow.StepNo}關「{workflow.StepName}」被駁回",
            _ => $"審查中；第{workflow.StepNo}關「{workflow.StepName}」待審中"
        };
        return new()
        {
            Id = workflow.Id,
            RackNo = workflow.RackNo,
            StepNo = workflow.StepNo,
            StepName = workflow.StepName,
            Applicant = workflow.Applicant,
            Custodian = workflow.StepNo % 2 == 0 ? "陳美玲" : "王小明",
            ApplyDate = workflow.UpdatedAt.ToString("yyyy-MM-dd"),
            DeviceName = $"{workflow.RackNo} 伺服器設備",
            Status = workflow.Status,
            ReviewStatus = reviewStatus,
            ReviewStep = workflow.StepNo,
            ReviewText = reviewText,
            Remark = workflow.Status == "更新在途中" ? "設備更換申請已送出，等待審查關卡放行。" : workflow.Status == "待更新" ? "第2關設備驗證未通過，待補件後重新送審。" : "流程已完成並歸檔。",
            PdfUrl = "/attachments/apply-form-demo.pdf",
            UpdatedAt = workflow.UpdatedAt.ToString("yyyy-MM-dd HH:mm:ss")
        };
    }
}
