// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
namespace DCIM.Api.Models;

public sealed class RackDto
{
    public string RackNo { get; set; } = string.Empty;
    public string Zone { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public string Status { get; set; } = "Green";
    public int HealthPercent { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public string IntroRacks { get; set; } = string.Empty;
    public string SysInfo { get => IntroRacks; set => IntroRacks = value; }
    public string ApplyStatus { get; set; } = string.Empty;
    public string RackOwner { get; set; } = string.Empty;
    public ApplyFormDto? ApplyForm { get; set; }
}

public sealed class ApplyFormDto
{
    public string ApplyNo { get; set; } = string.Empty;
    public string RackNo { get; set; } = string.Empty;
    public string ULocation { get; set; } = string.Empty;
    public string Applicant { get; set; } = string.Empty;
    public string ApplicantDepartment { get; set; } = string.Empty;
    public string AssetNo { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string ExpectedInDate { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public sealed class RackPositionDto
{
    public string RackNo { get; set; } = string.Empty;
    public double X { get; set; }
    public double Y { get; set; }
    public string IntroRacks { get; set; } = string.Empty;
    public string SysInfo { get => IntroRacks; set => IntroRacks = value; }
}

public sealed class RackPositionSaveRequest
{
    public List<RackPositionDto> Positions { get; set; } = new();
}

public sealed class DeviceDto
{
    public string RackNo { get; set; } = string.Empty;
    public int U { get; set; }
    public string Hid { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string Ip { get; set; } = string.Empty;
    public string NetworkType { get; set; } = "軍網";
    public int HealthPercent { get; set; }
    public string Status { get; set; } = "Green";
    public string Custodian { get; set; } = string.Empty;
    public string OwnerDepartment { get; set; } = string.Empty;
    public string Applicant { get; set; } = string.Empty;
    public string ApplicantDepartment { get; set; } = string.Empty;
    public List<PartDto> Parts { get; set; } = new();
    public bool IsMerged { get; set; }
    public int MergeMasterU { get; set; }
    public string MergeGroupId { get; set; } = string.Empty;
}

public sealed class PartDto
{
    public string PartName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string LastReplaceTime { get; set; } = string.Empty;
}

public sealed class RackSysInfoSaveRequest
{
    public string RackNo { get; set; } = string.Empty;
    public string IntroRacks { get; set; } = string.Empty;
    public string SysInfo { get => IntroRacks; set => IntroRacks = value; }
}

public sealed class RackSysInfoDto
{
    public string RackNo { get; set; } = string.Empty;
    public string IntroRacks { get; set; } = string.Empty;
    public string SysInfo { get => IntroRacks; set => IntroRacks = value; }
}


public sealed class RackSearchResultDto
{
    public bool Found { get; set; }
    public string RackNo { get; set; } = string.Empty;
    public int U { get; set; } = 1;
    public string AssetNo { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public sealed class RackAuditLogDto
{
    public long Id { get; set; }
    public string ObjectType { get; set; } = string.Empty;
    public string ObjectId { get; set; } = string.Empty;
    public string BeforeState { get; set; } = string.Empty;
    public string AfterState { get; set; } = string.Empty;
    public string ModifiedBy { get; set; } = string.Empty;
    public string ModifiedAt { get; set; } = string.Empty;
    public string ClientIp { get; set; } = string.Empty;
}

public sealed class MapConfigDto
{
    public string MapName { get; set; } = "機房櫃位2D配置圖";
    public double ScaleRatio { get; set; } = 1.0;
    public string ImagePath { get; set; } = "/images/room-layout-base.jpg";
    public string UpdatedAt { get; set; } = string.Empty;
}

public sealed class RackLayoutSaveRequest
{
    public List<RackPositionDto> Positions { get; set; } = new();
    public double ScaleRatio { get; set; } = 1.0;
    public string MapName { get; set; } = "機房櫃位2D配置圖";
    public string ImagePath { get; set; } = "/images/room-layout-base.jpg";
}


public sealed class RackOwnerSaveRequest
{
    public string RackNo { get; set; } = string.Empty;
    public string RackOwner { get; set; } = string.Empty;
}

public sealed class RackManualStatusSaveRequest
{
    public string RackNo { get; set; } = string.Empty;
    public int U { get; set; }
    public string Status { get; set; } = "Auto";
    public bool IsManual { get; set; }
}

public sealed class RackManualStatusDto
{
    public string RackNo { get; set; } = string.Empty;
    public int U { get; set; }
    public string Status { get; set; } = "Auto";
    public bool IsManual { get; set; }
    public string UpdatedAt { get; set; } = string.Empty;
}

public sealed class RackMergeSaveRequest
{
    public string RackNo { get; set; } = string.Empty;
    public List<int> Units { get; set; } = new();
    public bool IsMerged { get; set; }
}

public sealed class RackMergeDto
{
    public string RackNo { get; set; } = string.Empty;
    public List<int> Units { get; set; } = new();
    public bool IsMerged { get; set; }
    public int MergeMasterU { get; set; }
    public string MergeGroupId { get; set; } = string.Empty;
}
