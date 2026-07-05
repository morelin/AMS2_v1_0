// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using DCIM.Api.Services;
using AMS.Web.Services.System;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Data.SqlClient;
using System.Text.Json;



var builder = WebApplication.CreateBuilder(args);

builder.Configuration["ApiBaseUrl"] = builder.Configuration["ApiBaseUrl"] ?? "";


// 讀取 sysconfig.json：政府標案部署時可直接調整 needLogin、Log 路徑與 API 設定，不需重新編譯。
var sysConfigJsonPath = Path.Combine(builder.Environment.ContentRootPath, "sysconfig.json");
if (File.Exists(sysConfigJsonPath))
{
    using var jsonDocument = JsonDocument.Parse(File.ReadAllText(sysConfigJsonPath));

    foreach (var property in jsonDocument.RootElement.EnumerateObject())
    {
        builder.Configuration[$"SysConfig:{property.Name}"] = property.Value.ValueKind switch
        {
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => property.Value.ToString()
        };
    }
}

var sysConfigPath = Path.Combine(builder.Environment.ContentRootPath, "sysConfig.txt");
if (File.Exists(sysConfigPath))
{
    foreach (var rawLine in File.ReadAllLines(sysConfigPath))
    {
        var line = rawLine.Trim();
        if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;
        var index = line.IndexOf('=');
        if (index <= 0) continue;
        builder.Configuration[$"SysConfig:{line[..index].Trim()}"] = line[(index + 1)..].Trim();
    }
}
var configuredSystemUrl = builder.Configuration["SysConfig:SystemUrl"];
if (builder.Environment.IsDevelopment() && !string.IsNullOrWhiteSpace(configuredSystemUrl))
{
    // Debug 模式可沿用 sysConfig 指定 localhost；IIS 發佈時改走同一網站相對路徑 /api/*，不綁定固定 Port。
    builder.WebHost.UseUrls(configuredSystemUrl);
}

builder.Services.AddControllersWithViews();
builder.Services.AddControllers();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AmsDcimCors", policy =>
    {
        policy
            .WithOrigins(
                "https://localhost", "http://localhost",
                "https://ims2.mnd.mil.tw", "http://ims2.mnd.mil.tw",
                "https://ams2.mnd.mil.tw", "http://ams2.mnd.mil.tw")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.Configure<JsonOptions>(options =>
{
    options.SerializerOptions.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
});
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "資訊資產與機房維運整合平台（AMS V15 API）",
        Version = "v15",
        Description = "中文（English）：資訊資產 MFA 驗證、Menu、Role、組織圖、DCIM WebGIS、42U、Workflow、Inventory 整合 Swagger API。"
    });

    // Swagger Tags 中文加註：避免 Swagger UI 只顯示英文 Controller 名稱。
    options.TagActionsBy(api =>
    {
        var controller = api.ActionDescriptor.RouteValues.TryGetValue("controller", out var c) ? c ?? "API" : "API";
        var tag = controller switch
        {
            "Inventory" => "Inventory（存貨）",
            "Rack" => "Rack（機櫃）",
            "Workflow" => "Workflow（機房流程）",
            "Logs" => "Logs（記錄）",
            "UiAdmin" => "UiAdmin（介面管理）",
            "AuthStage" => "AuthStage（登入驗證關卡）",
            "LoginRecord" => "LoginRecord（登入紀錄）",
            "Menu" => "Menu（選單）",
            "Role" => "Role（角色權限）",
            "Org" => "Org（組織圖）",
            "SysConfig" => "SysConfig（系統設定）",
            _ => $"{controller}（API）"
        };
        return new[] { tag };
    });
});

builder.Services.AddHttpClient("local", client =>
{
    client.BaseAddress = new Uri("/", UriKind.Relative);
});

builder.Services.AddSingleton<IFileLogService, FileLogService>();
builder.Services.AddSingleton<IWorkflowService, WorkflowService>();
builder.Services.AddSingleton<IRackService, RackService>();
builder.Services.AddSingleton<IUiAdminService, UiAdminService>();
builder.Services.AddSingleton<IInventoryExcelService, InventoryExcelService>();
builder.Services.AddSingleton<SysConfigService>();

var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();
app.UseCors("AmsDcimCors");

// 根目錄功能列名稱目錄：Menu 英文功能名稱可直接對應 /InfoAsset、/RackOperation 等網址。
app.MapGet("/InfoAsset", context =>
{
    context.Response.Redirect("/Menu");
    return Task.CompletedTask;
});

app.MapGet("/RackOperation", context =>
{
    context.Response.Redirect("/DCIM");
    return Task.CompletedTask;
});

app.MapGet("/Workflow", context =>
{
    context.Response.Redirect("/DCIM#workflow");
    return Task.CompletedTask;
});

app.MapGet("/SystemAdmin", context =>
{
    context.Response.Redirect("/Main/MenuRoleAdmin");
    return Task.CompletedTask;
});

app.MapGet("/LoginAudit", context =>
{
    context.Response.Redirect("/Main/LoginRecordQuery");
    return Task.CompletedTask;
});

app.MapGet("/SwaggerAPI", context =>
{
    context.Response.Redirect("/swagger");
    return Task.CompletedTask;
});


app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "資訊資產與機房維運整合平台（AMS V15 API）");
    options.RoutePrefix = "swagger";
    options.DocumentTitle = "中文（English）資訊資產與機房維運整合平台 Swagger API";
});

app.MapControllers();
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapGet("/health", () => Results.Ok(new
{
    system = "IAM_DCIM_ENTERPRISE_V15_SINGLE443_ONEPROJECT",
    mode = "Single IIS 443 / Single ASP.NET Core Project",
    provider = nameof(SqlConnection),
    home = "/",
    swagger = "/swagger"
}));

app.Run();
