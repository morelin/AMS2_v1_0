// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
namespace IAM.Api.Models;

public class AuthVerifyRequest
{
    public string SourceSystem { get; set; } = "Frontend";
    public string Account { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string CardPassword { get; set; } = string.Empty;
}

public class MenuRoleRequest
{
    public int Id { get; set; }
    public string RoleCode { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public string MenuText { get; set; } = string.Empty;
    public string MenuUrl { get; set; } = string.Empty;
    public string ApiUrl { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
}

public class UserRoleAssignRequest
{
    public int Id { get; set; }
    public string UserGuid { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string RoleCode { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
}
