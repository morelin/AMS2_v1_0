// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using DCIM.Api.Models;
using Microsoft.Data.SqlClient;

namespace DCIM.Api.Services;

public interface IWorkflowService
{
    WorkflowDto GetCurrent(string rackNo);
    IReadOnlyList<WorkflowDto> GetQueue(DateOnly? applyDate = null);
    IReadOnlyList<WorkflowDto> SearchApplications(string? applicant, string? custodian, DateOnly? applyDate);
}

public sealed class WorkflowService : IWorkflowService
{
    private readonly IConfiguration _configuration;
    private readonly List<Workflow> _items = new()
    {
        new Workflow { Id="WF-20260505-001", RackNo="A01", StepNo=1, StepName="櫃位審核", Applicant="王小明 / 資訊處-系統維運科", Status="更新在途中", UpdatedAt=DateTime.Today.AddHours(9).AddMinutes(8)},
        new Workflow { Id="WF-20260505-002", RackNo="B08", StepNo=2, StepName="設備進出驗證", Applicant="陳美玲 / 資料中心-機房管理科", Status="待更新", UpdatedAt=DateTime.Today.AddHours(10).AddMinutes(18)},
        new Workflow { Id="WF-20260505-003", RackNo="C16", StepNo=3, StepName="完成盤點與歸檔", Applicant="林志偉 / 資安中心-SOC組", Status="正常", UpdatedAt=DateTime.Today.AddHours(11).AddMinutes(31)}
    };

    public WorkflowService(IConfiguration configuration) => _configuration = configuration;

    public WorkflowDto GetCurrent(string rackNo)
    {
        var sql = TryLoadQueueFromMssql(DateOnly.FromDateTime(DateTime.Today));
        var workflow = (sql ?? _items.Select(WorkflowDto.FromEntity).ToList())
            .FirstOrDefault(x => x.RackNo.Equals(rackNo, StringComparison.OrdinalIgnoreCase));
        return workflow ?? WorkflowDto.Demo(rackNo);
    }

    public IReadOnlyList<WorkflowDto> GetQueue(DateOnly? applyDate = null)
    {
        var date = applyDate ?? DateOnly.FromDateTime(DateTime.Today);
        var sql = TryLoadQueueFromMssql(date);
        if (sql is { Count: > 0 }) return sql;
        return _items
            .Where(x => DateOnly.FromDateTime(x.UpdatedAt) == date || date == DateOnly.FromDateTime(DateTime.Today))
            .OrderBy(x => x.StepNo)
            .ThenByDescending(x => x.UpdatedAt)
            .Select(WorkflowDto.FromEntity)
            .ToList();
    }


    public IReadOnlyList<WorkflowDto> SearchApplications(string? applicant, string? custodian, DateOnly? applyDate)
    {
        var sql = TrySearchApplicationsFromMssql(applicant, custodian, applyDate);
        if (sql is { Count: > 0 }) return sql;
        var list = _items.Select(WorkflowDto.FromEntity).ToList();
        if (!string.IsNullOrWhiteSpace(applicant)) list = list.Where(x => x.Applicant.Contains(applicant, StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(custodian)) list = list.Where(x => x.Custodian.Contains(custodian, StringComparison.OrdinalIgnoreCase)).ToList();
        if (applyDate.HasValue) list = list.Where(x => x.ApplyDate == applyDate.Value.ToString("yyyy-MM-dd")).ToList();
        return list.OrderByDescending(x => x.UpdatedAt).ToList();
    }

    private List<WorkflowDto>? TrySearchApplicationsFromMssql(string? applicant, string? custodian, DateOnly? applyDate)
    {
        var connStr = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr)) return null;
        try
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
IF OBJECT_ID('dbo.MachineRoomApplyQueue','U') IS NULL
    SELECT TOP 0 CAST('' AS NVARCHAR(30)) Id;
ELSE
BEGIN
    IF COL_LENGTH('dbo.MachineRoomApplyQueue','Custodian') IS NULL ALTER TABLE dbo.MachineRoomApplyQueue ADD Custodian NVARCHAR(100) NULL;
    IF COL_LENGTH('dbo.MachineRoomApplyQueue','DeviceName') IS NULL ALTER TABLE dbo.MachineRoomApplyQueue ADD DeviceName NVARCHAR(200) NULL;
    SELECT ApplyNo AS Id, RackNo, ISNULL(StepNo,1) AS StepNo, ISNULL(StepName,N'櫃位審核') AS StepName,
           ISNULL(Applicant,N'') AS Applicant, ISNULL(Custodian,N'') AS Custodian, ISNULL(DeviceName,N'') AS DeviceName,
           ISNULL(ReviewStatus,N'Pending') AS ReviewStatus, ISNULL(Remark,N'') AS Remark,
           ISNULL(PdfUrl,N'/attachments/apply-form-demo.pdf') AS PdfUrl, ISNULL(ApplyDate, UpdatedAt) AS ApplyDate,
           ISNULL(UpdatedAt,GETDATE()) AS UpdatedAt
    FROM dbo.MachineRoomApplyQueue
    WHERE (@Applicant=N'' OR ISNULL(Applicant,N'') LIKE N'%'+@Applicant+N'%')
      AND (@Custodian=N'' OR ISNULL(Custodian,N'') LIKE N'%'+@Custodian+N'%')
      AND (@ApplyDate IS NULL OR CAST(ISNULL(ApplyDate, UpdatedAt) AS date)=@ApplyDate)
    ORDER BY UpdatedAt DESC;
END";
            cmd.Parameters.AddWithValue("@Applicant", (applicant ?? string.Empty).Trim());
            cmd.Parameters.AddWithValue("@Custodian", (custodian ?? string.Empty).Trim());
            cmd.Parameters.AddWithValue("@ApplyDate", applyDate.HasValue ? (object)applyDate.Value.ToDateTime(TimeOnly.MinValue) : DBNull.Value);
            using var rd = cmd.ExecuteReader();
            var list = new List<WorkflowDto>();
            while (rd.Read()) list.Add(ReadWorkflowDto(rd));
            return list;
        }
        catch { return null; }
    }

    private List<WorkflowDto>? TryLoadQueueFromMssql(DateOnly date)
    {
        var connStr = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr)) return null;
        try
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
IF OBJECT_ID('dbo.MachineRoomApplyQueue','U') IS NULL
    SELECT TOP 0 CAST('' AS NVARCHAR(30)) Id;
ELSE
    SELECT ApplyNo AS Id,
           RackNo,
           ISNULL(StepNo,1) AS StepNo,
           ISNULL(StepName,N'櫃位審核') AS StepName,
           ISNULL(Applicant,N'') AS Applicant,
           ISNULL(ReviewStatus,N'Pending') AS ReviewStatus,
           ISNULL(Remark,N'') AS Remark,
           ISNULL(PdfUrl,N'/attachments/apply-form-demo.pdf') AS PdfUrl,
           ISNULL(UpdatedAt,GETDATE()) AS UpdatedAt
    FROM dbo.MachineRoomApplyQueue
    WHERE CAST(ISNULL(ApplyDate, UpdatedAt) AS date)=@ApplyDate
    ORDER BY StepNo, UpdatedAt DESC;";
            cmd.Parameters.AddWithValue("@ApplyDate", date.ToDateTime(TimeOnly.MinValue));
            using var rd = cmd.ExecuteReader();
            var list = new List<WorkflowDto>();
            while (rd.Read())
            {
                list.Add(ReadWorkflowDto(rd));
            }
            return list;
        }
        catch { return null; }
    }


    private static WorkflowDto ReadWorkflowDto(SqlDataReader rd)
    {
        var raw = Convert.ToString(rd["ReviewStatus"]) ?? "Pending";
        var status = NormalizeReviewStatus(raw);
        var step = Convert.ToInt32(rd["StepNo"]);
        var stepName = Convert.ToString(rd["StepName"]) ?? string.Empty;
        var applyDateObj = HasColumn(rd, "ApplyDate") ? rd["ApplyDate"] : rd["UpdatedAt"];
        return new WorkflowDto
        {
            Id = Convert.ToString(rd["Id"]) ?? string.Empty,
            RackNo = Convert.ToString(rd["RackNo"]) ?? string.Empty,
            StepNo = step,
            StepName = stepName,
            Applicant = Convert.ToString(rd["Applicant"]) ?? string.Empty,
            Custodian = HasColumn(rd, "Custodian") ? Convert.ToString(rd["Custodian"]) ?? string.Empty : string.Empty,
            DeviceName = HasColumn(rd, "DeviceName") ? Convert.ToString(rd["DeviceName"]) ?? string.Empty : string.Empty,
            ApplyDate = Convert.ToDateTime(applyDateObj).ToString("yyyy-MM-dd"),
            Status = status,
            ReviewStatus = status,
            ReviewStep = step,
            ReviewText = status == "Approved" ? "已通過" : status == "Rejected" ? $"已駁回；在第{step}關「{stepName}」被駁回" : $"審查中；第{step}關「{stepName}」待審中",
            Remark = Convert.ToString(rd["Remark"]) ?? string.Empty,
            PdfUrl = Convert.ToString(rd["PdfUrl"]) ?? "/attachments/apply-form-demo.pdf",
            UpdatedAt = Convert.ToDateTime(rd["UpdatedAt"]).ToString("yyyy-MM-dd HH:mm:ss")
        };
    }

    private static bool HasColumn(SqlDataReader rd, string name)
    {
        for (var i = 0; i < rd.FieldCount; i++)
        {
            if (string.Equals(rd.GetName(i), name, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    private static string NormalizeReviewStatus(string status) => status.Trim().ToLowerInvariant() switch
    {
        "approved" or "pass" or "已通過" or "通過" or "正常" => "Approved",
        "rejected" or "reject" or "已駁回" or "駁回" or "待更新" => "Rejected",
        _ => "Pending"
    };
}
