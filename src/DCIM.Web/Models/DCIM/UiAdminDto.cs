// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
namespace DCIM.Api.Models;

public sealed class LoginButtonConfigDto
{
    public string ButtonText { get; set; } = "登入";
    public string ButtonColor { get; set; } = "#7dd3fc";
    public string SuccessText { get; set; } = "登入通過";
    public string SuccessColor { get; set; } = "#22c55e";
    public string ModifiedBy { get; set; } = "管理者";
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}

public sealed class LoginButtonConfigSaveRequest
{
    public string? ButtonText { get; set; }
    public string? ButtonColor { get; set; }
    public string? SuccessText { get; set; }
    public string? SuccessColor { get; set; }
    public string? ModifiedBy { get; set; }
}

public sealed class MenuApiUrlDto
{
    public int Id { get; set; }
    public string MenuText { get; set; } = string.Empty;
    public string ApiUrl { get; set; } = string.Empty;
    public int SortNo { get; set; }
    public bool IsEnabled { get; set; } = true;
    public string ModifiedBy { get; set; } = "管理者";
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}

public sealed class MenuApiUrlSaveRequest
{
    public int Id { get; set; }
    public string? MenuText { get; set; }
    public string? ApiUrl { get; set; }
    public int SortNo { get; set; }
    public bool IsEnabled { get; set; } = true;
    public string? ModifiedBy { get; set; }
}
