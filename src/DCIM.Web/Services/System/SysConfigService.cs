// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using System.Text;

namespace AMS.Web.Services.System;

public sealed class SysConfigService
{
    private readonly IWebHostEnvironment _environment;
    private readonly object _lock = new();

    public SysConfigService(IWebHostEnvironment environment)
    {
        _environment = environment;
        EnsureExists();
    }

    public string ConfigPath => Path.Combine(_environment.ContentRootPath, "sysConfig.txt");

    public Dictionary<string, string> ReadAll()
    {
        EnsureExists();
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in File.ReadAllLines(ConfigPath, Encoding.UTF8))
        {
            var text = line.Trim();
            if (string.IsNullOrWhiteSpace(text) || text.StartsWith("#")) continue;
            var idx = text.IndexOf('=');
            if (idx <= 0) continue;
            var key = text[..idx].Trim();
            var value = text[(idx + 1)..].Trim();
            result[key] = value;
        }
        return result;
    }

    public string Get(string key, string fallback = "")
    {
        var all = ReadAll();
        return all.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : fallback;
    }

    public void SaveAll(Dictionary<string, string> values)
    {
        lock (_lock)
        {
            var merged = File.Exists(ConfigPath) ? ReadAllWithoutEnsure() : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in values)
                merged[kv.Key] = kv.Value ?? string.Empty;

            var sb = new StringBuilder();
            sb.AppendLine("# AMS V15 系統設定檔");
            sb.AppendLine("# 格式：Key=Value；封閉內網可直接修改本檔或由後台設定頁維護。");
            Write(sb, merged, "needLogin", "true");
            Write(sb, merged, "SystemUrl", "");
            Write(sb, merged, "LoginLogPath", @"C:\AMS2Log\IAMGateway");
            Write(sb, merged, "AdApiUrl", "/api/authstage/ad");
            Write(sb, merged, "SmartCardApiUrl", "/api/authstage/smartcard");
            File.WriteAllText(ConfigPath, sb.ToString(), new UTF8Encoding(false));
        }
    }

    private void EnsureExists()
    {
        if (File.Exists(ConfigPath)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath)!);
        WriteDefaultFile();
    }

    private Dictionary<string, string> ReadAllWithoutEnsure()
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in File.ReadAllLines(ConfigPath, Encoding.UTF8))
        {
            var text = line.Trim();
            if (string.IsNullOrWhiteSpace(text) || text.StartsWith("#")) continue;
            var idx = text.IndexOf('=');
            if (idx <= 0) continue;
            result[text[..idx].Trim()] = text[(idx + 1)..].Trim();
        }
        return result;
    }

    private void WriteDefaultFile()
    {
        var sb = new StringBuilder();
        sb.AppendLine("# AMS V15 系統設定檔");
        sb.AppendLine("# 格式：Key=Value；封閉內網可直接修改本檔或由後台設定頁維護。");
        sb.AppendLine("needLogin=true");
        sb.AppendLine("SystemUrl=");
        sb.AppendLine(@"LoginLogPath=C:\AMS2Log\IAMGateway");
        sb.AppendLine("AdApiUrl=/api/authstage/ad");
        sb.AppendLine("SmartCardApiUrl=/api/authstage/smartcard");
        File.WriteAllText(ConfigPath, sb.ToString(), new UTF8Encoding(false));
    }

    private static void Write(StringBuilder sb, Dictionary<string, string> values, string key, string fallback)
    {
        var value = values.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v : fallback;
        sb.Append(key).Append('=').AppendLine(value);
    }
}
