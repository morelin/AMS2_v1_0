// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using IAM.Api.Models;
using Microsoft.Data.SqlClient;
using System.Text;

namespace IAM.Api.Services;

public class IamDb
{
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public string LastMode { get; private set; } = "MSSQL";

    public IamDb(IConfiguration configuration, IWebHostEnvironment environment)
    {
        _configuration = configuration;
        _environment = environment;
    }

    private string ConnectionString =>
        _configuration.GetConnectionString("DefaultConnection")
        ?? _configuration.GetConnectionString("Default")
        ?? string.Empty;

    private Dictionary<string, string> SysConfig
    {
        get
        {
            var path = Path.Combine(_environment.ContentRootPath, "sysConfig.txt");
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(path)) return dict;
            foreach (var raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                var line = raw.Trim();
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;
                var idx = line.IndexOf('=');
                if (idx <= 0) continue;
                dict[line[..idx].Trim()] = line[(idx + 1)..].Trim();
            }
            return dict;
        }
    }

    private string LogRoot =>
        SysConfig.TryGetValue("LoginLogPath", out var path) && !string.IsNullOrWhiteSpace(path)
            ? path
            : @"C:\AMS2Log\IAMGateway";

    public string AdApiUrl =>
        SysConfig.TryGetValue("AdApiUrl", out var adUrl) ? adUrl : "";

    public string SmartCardApiUrl =>
        SysConfig.TryGetValue("SmartCardApiUrl", out var cardUrl) ? cardUrl : "";

    public void SaveLogin(
        string account,
        string userName,
        string dept,
        bool adPassed,
        bool cardPassed,
        string rawResponse)
    {
        Directory.CreateDirectory(LogRoot);

        System.IO.File.AppendAllText(
            Path.Combine(LogRoot, $"{DateTime.Now:yyyyMMdd}.log"),
            $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Account={account}, UserName={userName}, AD={adPassed}, Card={cardPassed}\r\n{rawResponse}\r\n---\r\n",
            new UTF8Encoding(true));

        try
        {
            using var connection = OpenConnection();
            EnsureTables(connection);

            using var command = new SqlCommand(
                """
                INSERT INTO LoginRecord(
                    Account,
                    UserName,
                    Dept,
                    AdPassed,
                    CardPassed,
                    Success,
                    RawResponse)
                VALUES(
                    @account,
                    @userName,
                    @dept,
                    @adPassed,
                    @cardPassed,
                    @success,
                    @rawResponse)
                """,
                connection);

            command.Parameters.AddWithValue("@account", account);
            command.Parameters.AddWithValue("@userName", userName);
            command.Parameters.AddWithValue("@dept", dept);
            command.Parameters.AddWithValue("@adPassed", adPassed);
            command.Parameters.AddWithValue("@cardPassed", cardPassed);
            command.Parameters.AddWithValue("@success", adPassed && cardPassed);
            command.Parameters.AddWithValue("@rawResponse", rawResponse);

            command.ExecuteNonQuery();
            LastMode = "MSSQL";
        }
        catch (Exception ex)
        {
            LastMode = "MSSQL-ERROR";
            Directory.CreateDirectory(LogRoot);
            System.IO.File.AppendAllText(
                Path.Combine(LogRoot, $"{DateTime.Now:yyyyMMdd}_error.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] 登入紀錄寫入 MSSQL 失敗：{ex.Message}\r\n",
                new UTF8Encoding(true));
            throw;
        }
    }

    public (List<object> Rows, int TotalCount, int Page, int PageSize, int TotalPages) QueryLoginRecords(
        string userName,
        string loginDate,
        int page = 1,
        int pageSize = 15)
    {
        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 15 : pageSize;
        pageSize = pageSize > 200 ? 200 : pageSize;

        using var connection = OpenConnection();
        EnsureTables(connection);

        using var countCommand = new SqlCommand(
            """
            SELECT COUNT(1)
            FROM LoginRecord
            WHERE
                (@userName = '' OR UserName LIKE '%' + @userName + '%' OR Account LIKE '%' + @userName + '%')
                AND
                (@loginDate = '' OR CONVERT(VARCHAR(10), CreateTime, 120) = @loginDate)
            """,
            connection);
        countCommand.Parameters.AddWithValue("@userName", userName ?? string.Empty);
        countCommand.Parameters.AddWithValue("@loginDate", loginDate ?? string.Empty);
        var totalCount = Convert.ToInt32(countCommand.ExecuteScalar());

        using var command = new SqlCommand(
            """
            SELECT
                Id,
                Account,
                UserName,
                Dept,
                AdPassed,
                CardPassed,
                Success,
                RawResponse,
                CreateTime
            FROM LoginRecord
            WHERE
                (@userName = '' OR UserName LIKE '%' + @userName + '%' OR Account LIKE '%' + @userName + '%')
                AND
                (@loginDate = '' OR CONVERT(VARCHAR(10), CreateTime, 120) = @loginDate)
            ORDER BY CreateTime DESC, Id DESC
            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY
            """,
            connection);

        command.Parameters.AddWithValue("@userName", userName ?? string.Empty);
        command.Parameters.AddWithValue("@loginDate", loginDate ?? string.Empty);
        command.Parameters.AddWithValue("@offset", (page - 1) * pageSize);
        command.Parameters.AddWithValue("@pageSize", pageSize);

        var rows = new List<object>();

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            rows.Add(
                new
                {
                    Id = reader["Id"],
                    Account = reader["Account"]?.ToString(),
                    UserName = reader["UserName"]?.ToString(),
                    Dept = reader["Dept"]?.ToString(),
                    AdPassed = reader["AdPassed"],
                    CardPassed = reader["CardPassed"],
                    Success = reader["Success"],
                    RawResponse = reader["RawResponse"]?.ToString(),
                    CreateTime = reader["CreateTime"]?.ToString()
                });
        }

        LastMode = "MSSQL";
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        return (rows, totalCount, page, pageSize, totalPages);
    }

    public List<object> ListMenuRoles()
    {
        try
        {
            using var connection = OpenConnection();
            EnsureTables(connection);

            using var command = new SqlCommand(
                """
                SELECT
                    Id,
                    RoleCode,
                    RoleName,
                    MenuText,
                    MenuUrl,
                    ApiUrl,
                    Enabled
                FROM MenuRole
                ORDER BY RoleCode, Id
                """,
                connection);

            var rows = new List<object>();

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                rows.Add(
                    new
                    {
                        Id = reader["Id"],
                        RoleCode = reader["RoleCode"]?.ToString(),
                        RoleName = reader["RoleName"]?.ToString(),
                        MenuText = reader["MenuText"]?.ToString(),
                        MenuUrl = reader["MenuUrl"]?.ToString(),
                        ApiUrl = reader["ApiUrl"]?.ToString(),
                        Enabled = reader["Enabled"]
                    });
            }

            return rows;
        }
        catch
        {
            throw;
        }
    }

    public object SaveMenuRole(MenuRoleRequest request)
    {
        try
        {
            using var connection = OpenConnection();
            EnsureTables(connection);

            if (request.Id <= 0)
            {
                using var command = new SqlCommand(
                    """
                    INSERT INTO MenuRole(
                        RoleCode,
                        RoleName,
                        MenuText,
                        MenuUrl,
                        ApiUrl,
                        Enabled)
                    VALUES(
                        @roleCode,
                        @roleName,
                        @menuText,
                        @menuUrl,
                        @apiUrl,
                        @enabled)
                    """,
                    connection);

                AddMenuRoleParameters(command, request);
                command.ExecuteNonQuery();
            }
            else
            {
                using var command = new SqlCommand(
                    """
                    UPDATE MenuRole
                    SET
                        RoleCode = @roleCode,
                        RoleName = @roleName,
                        MenuText = @menuText,
                        MenuUrl = @menuUrl,
                        ApiUrl = @apiUrl,
                        Enabled = @enabled,
                        UpdateTime = GETDATE()
                    WHERE Id = @id
                    """,
                    connection);

                AddMenuRoleParameters(command, request);
                command.Parameters.AddWithValue("@id", request.Id);
                command.ExecuteNonQuery();
            }

            return new { Success = true, Mode = "MSSQL" };
        }
        catch
        {
            throw;
        }
    }

    public object DeleteMenuRole(int id)
    {
        try
        {
            using var connection = OpenConnection();
            EnsureTables(connection);

            using var command = new SqlCommand(
                "DELETE FROM MenuRole WHERE Id = @id",
                connection);

            command.Parameters.AddWithValue("@id", id);
            command.ExecuteNonQuery();

            return new { Success = true, Mode = "MSSQL" };
        }
        catch
        {
            throw;
        }
    }

    public List<object> ListUserRoleAssigns()
    {
        try
        {
            using var connection = OpenConnection();
            EnsureTables(connection);

            using var command = new SqlCommand(
                """
                SELECT
                    Id,
                    UserGuid,
                    UserName,
                    RoleCode,
                    Enabled
                FROM UserRoleAssign
                ORDER BY Id DESC
                """,
                connection);

            var rows = new List<object>();

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                rows.Add(
                    new
                    {
                        Id = reader["Id"],
                        UserGuid = reader["UserGuid"]?.ToString(),
                        UserName = reader["UserName"]?.ToString(),
                        RoleCode = reader["RoleCode"]?.ToString(),
                        Enabled = reader["Enabled"]
                    });
            }

            return rows;
        }
        catch
        {
            throw;
        }
    }

    public object SaveUserRoleAssign(UserRoleAssignRequest request)
    {
        try
        {
            using var connection = OpenConnection();
            EnsureTables(connection);

            if (request.Id <= 0)
            {
                using var command = new SqlCommand(
                    """
                    INSERT INTO UserRoleAssign(
                        UserGuid,
                        UserName,
                        RoleCode,
                        Enabled)
                    VALUES(
                        @userGuid,
                        @userName,
                        @roleCode,
                        @enabled)
                    """,
                    connection);

                AddUserRoleAssignParameters(command, request);
                command.ExecuteNonQuery();
            }
            else
            {
                using var command = new SqlCommand(
                    """
                    UPDATE UserRoleAssign
                    SET
                        UserGuid = @userGuid,
                        UserName = @userName,
                        RoleCode = @roleCode,
                        Enabled = @enabled,
                        UpdateTime = GETDATE()
                    WHERE Id = @id
                    """,
                    connection);

                AddUserRoleAssignParameters(command, request);
                command.Parameters.AddWithValue("@id", request.Id);
                command.ExecuteNonQuery();
            }

            return new { Success = true, Mode = "MSSQL" };
        }
        catch
        {
            throw;
        }
    }

    public object DeleteUserRoleAssign(int id)
    {
        try
        {
            using var connection = OpenConnection();
            EnsureTables(connection);

            using var command = new SqlCommand(
                "DELETE FROM UserRoleAssign WHERE Id = @id",
                connection);

            command.Parameters.AddWithValue("@id", id);
            command.ExecuteNonQuery();

            return new { Success = true, Mode = "MSSQL" };
        }
        catch
        {
            throw;
        }
    }

    public void EnsureTables(SqlConnection connection)
    {
        using var command = new SqlCommand(
            """
            IF OBJECT_ID('LoginRecord') IS NULL
            CREATE TABLE LoginRecord(
                Id INT IDENTITY PRIMARY KEY,
                Account NVARCHAR(100),
                UserName NVARCHAR(100),
                Dept NVARCHAR(100),
                AdPassed BIT,
                CardPassed BIT,
                Success BIT,
                RawResponse NVARCHAR(MAX),
                CreateTime DATETIME DEFAULT GETDATE()
            );

            IF OBJECT_ID('MenuRole') IS NULL
            CREATE TABLE MenuRole(
                Id INT IDENTITY PRIMARY KEY,
                RoleCode NVARCHAR(50),
                RoleName NVARCHAR(100),
                MenuText NVARCHAR(100),
                MenuUrl NVARCHAR(500),
                ApiUrl NVARCHAR(500),
                Enabled BIT DEFAULT 1,
                UpdateTime DATETIME DEFAULT GETDATE()
            );

            IF OBJECT_ID('UserRoleAssign') IS NULL
            CREATE TABLE UserRoleAssign(
                Id INT IDENTITY PRIMARY KEY,
                UserGuid NVARCHAR(80),
                UserName NVARCHAR(100),
                RoleCode NVARCHAR(50),
                Enabled BIT DEFAULT 1,
                UpdateTime DATETIME DEFAULT GETDATE()
            );

            IF NOT EXISTS(SELECT 1 FROM MenuRole)
            BEGIN
                INSERT INTO MenuRole(RoleCode, RoleName, MenuText, MenuUrl, ApiUrl, Enabled)
                VALUES
                (N'ADMIN', N'系統管理者', N'InfoAsset（資訊資產系統）', N'/InfoAsset', N'/api/menu/by-guid', 1),
                (N'ADMIN', N'系統管理者', N'RackOperation（機房維運系統）', N'/RackOperation', N'/api/rack/list', 1),
                (N'ADMIN', N'系統管理者', N'Workflow（設備進出申請）', N'/Workflow', N'/api/workflow/today', 1),
                (N'ADMIN', N'系統管理者', N'LoginAudit（登入紀錄查詢）', N'/LoginAudit', N'/api/logins/query', 1),
                (N'ADMIN', N'系統管理者', N'SystemAdmin（Menu角色權限設定）', N'/SystemAdmin', N'/api/roles/menu-roles', 1),
                (N'ADMIN', N'系統管理者', N'SwaggerAPI（後端API文件）', N'/SwaggerAPI', N'/swagger/v1/swagger.json', 1);
            END

            IF NOT EXISTS(SELECT 1 FROM UserRoleAssign)
            BEGIN
                INSERT INTO UserRoleAssign(UserGuid, UserName, RoleCode, Enabled)
                VALUES
                (N'9B35C0AE-DEMO-4711-ABCD-USER0001', N'林美麗', N'ADMIN', 1);
            END
            """,
            connection);

        command.ExecuteNonQuery();
    }

    private SqlConnection OpenConnection()
    {
        // SQL SERVER 驗證：連線字串請於 appsettings.json 或 IIS 環境設定填入 User ID / Password。
        var connection = new SqlConnection(ConnectionString);
        connection.Open();
        return connection;
    }

    private static void AddMenuRoleParameters(
        SqlCommand command,
        MenuRoleRequest request)
    {
        command.Parameters.AddWithValue("@roleCode", request.RoleCode);
        command.Parameters.AddWithValue("@roleName", request.RoleName);
        command.Parameters.AddWithValue("@menuText", request.MenuText);
        command.Parameters.AddWithValue("@menuUrl", request.MenuUrl);
        command.Parameters.AddWithValue("@apiUrl", request.ApiUrl);
        command.Parameters.AddWithValue("@enabled", request.Enabled);
    }

    private static void AddUserRoleAssignParameters(
        SqlCommand command,
        UserRoleAssignRequest request)
    {
        command.Parameters.AddWithValue("@userGuid", request.UserGuid);
        command.Parameters.AddWithValue("@userName", request.UserName);
        command.Parameters.AddWithValue("@roleCode", request.RoleCode);
        command.Parameters.AddWithValue("@enabled", request.Enabled);
    }

    private static List<object> DefaultMenuRoles()
    {
        return new()
        {
            new
            {
                Id = 1,
                RoleCode = "ADMIN",
                RoleName = "系統管理者",
                MenuText = "LoginAudit（登入紀錄查詢）",
                MenuUrl = "/LoginAudit",
                ApiUrl = "/api/logins/query",
                Enabled = true
            },
            new
            {
                Id = 2,
                RoleCode = "ADMIN",
                RoleName = "系統管理者",
                MenuText = "SystemAdmin（Menu角色權限設定）",
                MenuUrl = "/SystemAdmin",
                ApiUrl = "/api/roles/menu-roles",
                Enabled = true
            }
        };
    }

    private static List<object> DefaultUserRoleAssigns()
    {
        return new()
        {
            new
            {
                Id = 1,
                UserGuid = "9B35C0AE-DEMO-4711-ABCD-USER0001",
                UserName = "林美麗",
                RoleCode = "ADMIN",
                Enabled = true
            }
        };
    }
}
