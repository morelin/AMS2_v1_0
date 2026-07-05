// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using DCIM.Api.Models;
using Microsoft.Data.SqlClient;

namespace DCIM.Api.Services;

public interface IUiAdminService
{
    LoginButtonConfigDto GetLoginButton();
    LoginButtonConfigDto SaveLoginButton(LoginButtonConfigSaveRequest request, string clientIp = "");
    IReadOnlyList<MenuApiUrlDto> GetMenus();
    MenuApiUrlDto SaveMenu(MenuApiUrlSaveRequest request, string clientIp = "");
    bool DeleteMenu(int id, string modifiedBy, string clientIp = "");
}

public sealed class UiAdminService : IUiAdminService
{
    private readonly IConfiguration _configuration;

    public UiAdminService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    private string ConnStr =>
        _configuration.GetConnectionString("DefaultConnection")
        ?? _configuration.GetConnectionString("Default")
        ?? string.Empty;

    public LoginButtonConfigDto GetLoginButton()
    {
        using var conn = OpenConnection();
        EnsureTables(conn);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT TOP 1 ButtonText,ButtonColor,SuccessText,SuccessColor,ModifiedBy,UpdatedAt FROM dbo.LoginButtonConfig ORDER BY Id DESC";
        using var rd = cmd.ExecuteReader();
        if (!rd.Read())
        {
            return new LoginButtonConfigDto
            {
                ButtonText = "登入",
                ButtonColor = "#7dd3fc",
                SuccessText = "登入通過",
                SuccessColor = "#22c55e",
                ModifiedBy = "管理者",
                UpdatedAt = DateTime.Now
            };
        }
        return new LoginButtonConfigDto
        {
            ButtonText = Convert.ToString(rd["ButtonText"]) ?? "登入",
            ButtonColor = Convert.ToString(rd["ButtonColor"]) ?? "#7dd3fc",
            SuccessText = Convert.ToString(rd["SuccessText"]) ?? "登入通過",
            SuccessColor = Convert.ToString(rd["SuccessColor"]) ?? "#22c55e",
            ModifiedBy = Convert.ToString(rd["ModifiedBy"]) ?? "管理者",
            UpdatedAt = Convert.ToDateTime(rd["UpdatedAt"])
        };
    }

    public LoginButtonConfigDto SaveLoginButton(LoginButtonConfigSaveRequest request, string clientIp = "")
    {
        var item = new LoginButtonConfigDto
        {
            ButtonText = Clean(request.ButtonText, "登入"),
            ButtonColor = NormalizeColor(request.ButtonColor, "#7dd3fc"),
            SuccessText = Clean(request.SuccessText, "登入通過"),
            SuccessColor = NormalizeColor(request.SuccessColor, "#22c55e"),
            ModifiedBy = Clean(request.ModifiedBy, "管理者"),
            UpdatedAt = DateTime.Now
        };

        using var conn = OpenConnection();
        EnsureTables(conn);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"DELETE FROM dbo.LoginButtonConfig;
INSERT INTO dbo.LoginButtonConfig(ButtonText,ButtonColor,SuccessText,SuccessColor,ModifiedBy,ClientIp,UpdatedAt)
VALUES(@ButtonText,@ButtonColor,@SuccessText,@SuccessColor,@ModifiedBy,@ClientIp,GETDATE());";
        cmd.Parameters.AddWithValue("@ButtonText", item.ButtonText);
        cmd.Parameters.AddWithValue("@ButtonColor", item.ButtonColor);
        cmd.Parameters.AddWithValue("@SuccessText", item.SuccessText);
        cmd.Parameters.AddWithValue("@SuccessColor", item.SuccessColor);
        cmd.Parameters.AddWithValue("@ModifiedBy", item.ModifiedBy);
        cmd.Parameters.AddWithValue("@ClientIp", clientIp ?? string.Empty);
        cmd.ExecuteNonQuery();
        return item;
    }

    public IReadOnlyList<MenuApiUrlDto> GetMenus()
    {
        using var conn = OpenConnection();
        EnsureTables(conn);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id,MenuText,ApiUrl,SortNo,IsEnabled,ModifiedBy,UpdatedAt FROM dbo.[Menu-API-URL] ORDER BY SortNo,Id";
        using var rd = cmd.ExecuteReader();
        var list = new List<MenuApiUrlDto>();
        while (rd.Read())
        {
            list.Add(new MenuApiUrlDto
            {
                Id = Convert.ToInt32(rd["Id"]),
                MenuText = Convert.ToString(rd["MenuText"]) ?? string.Empty,
                ApiUrl = Convert.ToString(rd["ApiUrl"]) ?? string.Empty,
                SortNo = Convert.ToInt32(rd["SortNo"]),
                IsEnabled = Convert.ToBoolean(rd["IsEnabled"]),
                ModifiedBy = Convert.ToString(rd["ModifiedBy"]) ?? "管理者",
                UpdatedAt = Convert.ToDateTime(rd["UpdatedAt"])
            });
        }
        return list;
    }

    public MenuApiUrlDto SaveMenu(MenuApiUrlSaveRequest request, string clientIp = "")
    {
        var item = new MenuApiUrlDto
        {
            Id = request.Id,
            MenuText = Clean(request.MenuText, "未命名功能"),
            ApiUrl = Clean(request.ApiUrl, "/api/racks"),
            SortNo = request.SortNo <= 0 ? 1 : request.SortNo,
            IsEnabled = request.IsEnabled,
            ModifiedBy = Clean(request.ModifiedBy, "管理者"),
            UpdatedAt = DateTime.Now
        };

        using var conn = OpenConnection();
        EnsureTables(conn);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
IF @Id > 0 AND EXISTS (SELECT 1 FROM dbo.[Menu-API-URL] WHERE Id=@Id)
BEGIN
    UPDATE dbo.[Menu-API-URL]
    SET MenuText=@MenuText,ApiUrl=@ApiUrl,SortNo=@SortNo,IsEnabled=@IsEnabled,ModifiedBy=@ModifiedBy,ClientIp=@ClientIp,UpdatedAt=GETDATE()
    WHERE Id=@Id;
    SELECT @Id;
END
ELSE
BEGIN
    INSERT INTO dbo.[Menu-API-URL](MenuText,ApiUrl,SortNo,IsEnabled,ModifiedBy,ClientIp,UpdatedAt)
    VALUES(@MenuText,@ApiUrl,@SortNo,@IsEnabled,@ModifiedBy,@ClientIp,GETDATE());
    SELECT CAST(SCOPE_IDENTITY() AS INT);
END";
        cmd.Parameters.AddWithValue("@Id", item.Id);
        cmd.Parameters.AddWithValue("@MenuText", item.MenuText);
        cmd.Parameters.AddWithValue("@ApiUrl", item.ApiUrl);
        cmd.Parameters.AddWithValue("@SortNo", item.SortNo);
        cmd.Parameters.AddWithValue("@IsEnabled", item.IsEnabled);
        cmd.Parameters.AddWithValue("@ModifiedBy", item.ModifiedBy);
        cmd.Parameters.AddWithValue("@ClientIp", clientIp ?? string.Empty);
        item.Id = Convert.ToInt32(cmd.ExecuteScalar());
        return item;
    }

    public bool DeleteMenu(int id, string modifiedBy, string clientIp = "")
    {
        using var conn = OpenConnection();
        EnsureTables(conn);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM dbo.[Menu-API-URL] WHERE Id=@Id";
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.ExecuteNonQuery();
        return true;
    }

    private SqlConnection OpenConnection()
    {
        if (string.IsNullOrWhiteSpace(ConnStr))
            throw new InvalidOperationException("尚未設定 MSSQL ConnectionStrings:DefaultConnection，系統採 MSSQL-only 模式。");
        var conn = new SqlConnection(ConnStr);
        conn.Open();
        return conn;
    }

    private static string Clean(string? value, string fallback) => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    private static string NormalizeColor(string? value, string fallback)
    {
        var v = Clean(value, fallback);
        return v.StartsWith('#') && (v.Length == 7 || v.Length == 4) ? v : fallback;
    }

    private static void EnsureTables(SqlConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
IF OBJECT_ID('dbo.LoginButtonConfig','U') IS NULL
BEGIN
    CREATE TABLE dbo.LoginButtonConfig(
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ButtonText NVARCHAR(50) NOT NULL DEFAULT N'登入',
        ButtonColor NVARCHAR(20) NOT NULL DEFAULT N'#7dd3fc',
        SuccessText NVARCHAR(50) NOT NULL DEFAULT N'登入通過',
        SuccessColor NVARCHAR(20) NOT NULL DEFAULT N'#22c55e',
        ModifiedBy NVARCHAR(100) NOT NULL DEFAULT N'管理者',
        ClientIp NVARCHAR(64) NULL,
        UpdatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
    );
    INSERT INTO dbo.LoginButtonConfig(ButtonText,ButtonColor,SuccessText,SuccessColor,ModifiedBy) VALUES(N'登入',N'#7dd3fc',N'登入通過',N'#22c55e',N'管理者');
END
IF OBJECT_ID('dbo.[Menu-API-URL]','U') IS NULL
BEGIN
    CREATE TABLE dbo.[Menu-API-URL](
        Id INT IDENTITY(1,1) PRIMARY KEY,
        MenuText NVARCHAR(100) NOT NULL,
        ApiUrl NVARCHAR(500) NOT NULL,
        SortNo INT NOT NULL DEFAULT 1,
        IsEnabled BIT NOT NULL DEFAULT 1,
        ModifiedBy NVARCHAR(100) NOT NULL DEFAULT N'管理者',
        ClientIp NVARCHAR(64) NULL,
        UpdatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
    );
    INSERT INTO dbo.[Menu-API-URL](MenuText,ApiUrl,SortNo) VALUES
    (N'機房機櫃配置平面圖',N'/api/racks',1),
    (N'本日進出機房申請排單',N'/api/workflow/queue',2),
    (N'SysLog Dashboard',N'/api/logs/SysLog',3);
END";
        cmd.ExecuteNonQuery();
    }
}
