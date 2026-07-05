// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using DCIM.Api.Models;

namespace DCIM.Api.Services;

public interface IFileLogService
{
    void WriteSys(string level, string message, string executeIp);
    void WriteUser(string level, string message, string executeIp);
    void WriteUserLog(HttpContext httpContext, string message);
    void WriteUerLog(HttpContext httpContext, string message);
    IReadOnlyList<LogEntry> ReadRecent(string category, int take = 100);
}

public sealed class FileLogService : IFileLogService
{
    private readonly string _root;
    public FileLogService(IConfiguration config)
    {
        _root = config["App:LogRoot"] ?? @"D:\AMS2-Log";
        Directory.CreateDirectory(Path.Combine(_root, "SysLog"));
        Directory.CreateDirectory(Path.Combine(_root, "UserLog"));
    }

    public void WriteSys(string level, string message, string executeIp) => Write("SysLog", level, message, executeIp);
    public void WriteUser(string level, string message, string executeIp) => Write("UserLog", level, message, executeIp);

    // 相容 RackController 既有呼叫：_logService.WriteUserLog(HttpContext, "...")
    // 避免 iFileLogService/IFileLogService 未包含 WriteUserLog 或誤拼 WriteUerLog 的編譯錯誤。
    public void WriteUserLog(HttpContext httpContext, string message)
    {
        var ip = ClientIpHelper.GetExecuteIp(httpContext);
        WriteUser("INFO", message, ip);
    }

    // 兼容舊版誤拼呼叫 WriteUerLog，避免既有 Controller 尚未同步改名時編譯失敗。
    public void WriteUerLog(HttpContext httpContext, string message) => WriteUserLog(httpContext, message);

    private void Write(string category, string level, string message, string executeIp)
    {
        var file = Path.Combine(_root, category, DateTime.Now.ToString("yyyyMMdd") + ".log");
        var line1 = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] {message}";
        var line2 = $"執行IP：{executeIp}";
        File.AppendAllText(file, line1 + Environment.NewLine + line2 + Environment.NewLine, System.Text.Encoding.UTF8);
    }

    public IReadOnlyList<LogEntry> ReadRecent(string category, int take = 100)
    {
        category = category.Equals("UserLog", StringComparison.OrdinalIgnoreCase) ? "UserLog" : "SysLog";
        var dir = Path.Combine(_root, category);
        if (!Directory.Exists(dir)) return Array.Empty<LogEntry>();
        var files = Directory.GetFiles(dir, "*.log").OrderByDescending(x => x).Take(7);
        var rows = new List<LogEntry>();
        foreach (var file in files)
        {
            var lines = File.ReadAllLines(file).Reverse().ToList();
            for (var i = 0; i < lines.Count - 1; i++)
            {
                var ipLine = lines[i];
                var eventLine = lines[i + 1];
                if (!ipLine.StartsWith("執行IP：")) continue;
                rows.Add(Parse(category, eventLine, ipLine));
                if (rows.Count >= take) return rows;
            }
        }
        return rows;
    }

    private static LogEntry Parse(string category, string eventLine, string ipLine)
    {
        var entry = new LogEntry { Category = category, ExecuteIp = ipLine.Replace("執行IP：", "") };
        try
        {
            var endTime = eventLine.IndexOf(']');
            entry.TimeStamp = eventLine.Substring(1, endTime - 1);
            var levelStart = eventLine.IndexOf('[', endTime + 1);
            var levelEnd = eventLine.IndexOf(']', levelStart + 1);
            entry.Level = eventLine.Substring(levelStart + 1, levelEnd - levelStart - 1);
            entry.Message = eventLine.Substring(levelEnd + 1).Trim();
        }
        catch
        {
            entry.Message = eventLine;
            entry.Level = "INFO";
        }
        return entry;
    }
}
