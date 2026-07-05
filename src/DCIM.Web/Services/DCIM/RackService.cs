// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using System.Collections.Concurrent;
using System.Text.Json;
using DCIM.Api.Models;
using Microsoft.Data.SqlClient;

namespace DCIM.Api.Services;

public interface IRackService
{
    IReadOnlyList<RackDto> GetRacks();
    RackDto GetRack(string rackNo);
    DeviceDto GetDevice(string rackNo, int u);
    IReadOnlyList<RackPositionDto> SavePositions(IEnumerable<RackPositionDto> positions, string modifiedBy = "系統", string clientIp = "");
    MapConfigDto GetMapConfig();
    MapConfigDto SaveMapConfig(MapConfigDto config, string modifiedBy = "系統", string clientIp = "");
    RackSysInfoDto GetSysInfo(string rackNo);
    RackSysInfoDto SaveSysInfo(string rackNo, string sysInfo, string modifiedBy = "系統", string clientIp = "");
    RackSysInfoDto SaveRackOwner(string rackNo, string rackOwner, string modifiedBy = "系統", string clientIp = "");
    RackMergeDto GetMergeSettings(string rackNo);
    RackMergeDto SaveMergeSettings(RackMergeSaveRequest request, string modifiedBy = "系統", string clientIp = "");
    IReadOnlyList<RackManualStatusDto> GetManualStatuses(string rackNo);
    RackManualStatusDto SaveManualStatus(RackManualStatusSaveRequest request, string modifiedBy = "系統", string clientIp = "");
    RackSearchResultDto Search(string? rackNo, string? assetNo);
}

public sealed class RackService : IRackService
{
    private readonly IConfiguration _configuration;
    private readonly ConcurrentDictionary<string, RackPositionDto> _positions = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> _sysInfo = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> _rackOwners = new(StringComparer.OrdinalIgnoreCase);
    private const int RackUCount = 42;
    private readonly ConcurrentDictionary<string, RackMergeDto> _mergeSettings = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, RackManualStatusDto> _manualStatuses = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _positionFile;
    private readonly string _sysInfoFile;
    private readonly string _mapConfigFile;
    private readonly string _ownerFile;
    private readonly string _mergeFile;
    private readonly string _manualStatusFile;

    public RackService(IConfiguration configuration)
    {
        _configuration = configuration;
        _positionFile = Path.Combine(AppContext.BaseDirectory, "App_Data", "rack-positions.json");
        _sysInfoFile = Path.Combine(AppContext.BaseDirectory, "App_Data", "rack-sysinfo.json");
        _mapConfigFile = Path.Combine(AppContext.BaseDirectory, "App_Data", "map-config.json");
        _ownerFile = Path.Combine(AppContext.BaseDirectory, "App_Data", "rack-owners.json");
        _mergeFile = Path.Combine(AppContext.BaseDirectory, "App_Data", "rack-merge.json");
        _manualStatusFile = Path.Combine(AppContext.BaseDirectory, "App_Data", "rack-manual-status.json");
        LoadPositionFile();
        LoadSysInfoFile();
        LoadOwnerFile();
        LoadMergeFile();
        LoadManualStatusFile();
    }

    public IReadOnlyList<RackDto> GetRacks()
    {
        // P5：第一層必須完整顯示 A/B/C/D/E/F/G/H 區所有機櫃。
        // 先建立標準機櫃清單，再以 MSSQL RacksMaster 的狀態、介紹、座標覆蓋。
        var merged = new Dictionary<string, RackDto>(StringComparer.OrdinalIgnoreCase);
        foreach (var spec in BuildRackSpecs())
        {
            var rack = BuildRack(spec.Zone, spec.NoInZone, spec.GlobalIndex, spec.Purpose);
            merged[rack.RackNo] = rack;
        }

        var sqlRacks = TryLoadRacksFromMssql();
        if (sqlRacks is { Count: > 0 })
        {
            foreach (var rack in sqlRacks)
            {
                if (string.IsNullOrWhiteSpace(rack.RackNo)) continue;
                merged[rack.RackNo.Trim().ToUpperInvariant()] = rack;
            }
        }

        foreach (var rack in merged.Values)
        {
            if (_positions.TryGetValue(rack.RackNo, out var pos))
            {
                rack.X = pos.X;
                rack.Y = pos.Y;
            }
            if (_sysInfo.TryGetValue(rack.RackNo, out var info)) rack.IntroRacks = info;
            if (_rackOwners.TryGetValue(rack.RackNo, out var owner)) rack.RackOwner = owner;
            if (string.IsNullOrWhiteSpace(rack.RackOwner)) rack.RackOwner = PickCustodian(Math.Abs(rack.RackNo.GetHashCode()) % RackUCount + 1);
        }

        return merged.Values
            .OrderBy(x => x.Zone)
            .ThenBy(x => int.TryParse(new string((x.RackNo ?? string.Empty).Skip(1).ToArray()), out var n) ? n : 999)
            .ToList();
    }

    public RackDto GetRack(string rackNo)
    {
        return GetRacks().FirstOrDefault(x => string.Equals(x.RackNo, rackNo, StringComparison.OrdinalIgnoreCase))
            ?? GetRacks().First();
    }

    public IReadOnlyList<RackPositionDto> SavePositions(IEnumerable<RackPositionDto> positions, string modifiedBy = "系統", string clientIp = "")
    {
        var saved = new List<RackPositionDto>();
        foreach (var p in positions)
        {
            if (string.IsNullOrWhiteSpace(p.RackNo)) continue;
            var rackNo = p.RackNo.Trim();
            var before = _positions.TryGetValue(rackNo, out var oldPos)
                ? JsonSerializer.Serialize(oldPos)
                : JsonSerializer.Serialize(new { RackNo = rackNo, X = 0, Y = 0, Source = "尚未定位" });
            var item = new RackPositionDto { RackNo = rackNo, X = Math.Round(p.X, 2), Y = Math.Round(p.Y, 2) };
            _positions[item.RackNo] = item;
            saved.Add(item);
            WriteAuditLog("RackPosition", item.RackNo, before, JsonSerializer.Serialize(item), modifiedBy, clientIp);
        }
        SavePositionFile();
        TrySavePositionsToMssql(saved);
        return saved;
    }

    public MapConfigDto GetMapConfig()
    {
        var sql = TryGetMapConfigFromMssql();
        if (sql != null) return sql;
        try
        {
            if (File.Exists(_mapConfigFile))
                return JsonSerializer.Deserialize<MapConfigDto>(File.ReadAllText(_mapConfigFile)) ?? new MapConfigDto();
        }
        catch { }
        return new MapConfigDto { ScaleRatio = 1.0, UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") };
    }

    public MapConfigDto SaveMapConfig(MapConfigDto config, string modifiedBy = "系統", string clientIp = "")
    {
        var item = new MapConfigDto
        {
            MapName = string.IsNullOrWhiteSpace(config.MapName) ? "機房櫃位2D配置圖" : config.MapName.Trim(),
            ImagePath = string.IsNullOrWhiteSpace(config.ImagePath) ? "/images/room-layout-base.jpg" : config.ImagePath.Trim(),
            ScaleRatio = Math.Round(Math.Max(0.6, Math.Min(1.8, config.ScaleRatio <= 0 ? 1.0 : config.ScaleRatio)), 2),
            UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        };
        Directory.CreateDirectory(Path.GetDirectoryName(_mapConfigFile)!);
        File.WriteAllText(_mapConfigFile, JsonSerializer.Serialize(item, new JsonSerializerOptions { WriteIndented = true }));
        TrySaveMapConfigToMssql(item);
        WriteAuditLog("MapConfig", item.MapName, "{}", JsonSerializer.Serialize(item), modifiedBy, clientIp);
        return item;
    }

    private static IEnumerable<(string Zone, int NoInZone, int GlobalIndex, string Purpose)> BuildRackSpecs()
    {
        var index = 1;
        foreach (var row in new[]
        {
            (Zone:"A", Count:12, Purpose:"只放置交換器"),
            (Zone:"B", Count:12, Purpose:"非通X室各單位可申請伺服器上架"),
            (Zone:"C", Count:12, Purpose:"非通X室各單位可申請伺服器上架"),
            (Zone:"D", Count:12, Purpose:"僅通X室各單位可申請伺服器上架"),
            (Zone:"E", Count:12, Purpose:"僅通X室各單位可申請伺服器上架"),
            (Zone:"F", Count:12, Purpose:"僅通X室各單位可申請伺服器上架"),
            (Zone:"G", Count:12, Purpose:"機房維運緩衝區 / 待分配櫃位"),
            (Zone:"H", Count:12, Purpose:"上櫃前測試區")
        })
        {
            for (var i = 1; i <= row.Count; i++)
            {
                yield return (row.Zone, i, index++, row.Purpose);
            }
        }
    }

    private static RackDto BuildRack(string zone, int noInZone, int globalIndex, string purpose)
    {
        // 狀態規則：Gray=空櫃可申請；LightBlue=灰色空櫃已被預約上架；Red/Yellow/Green=既有設備狀態。
        var status = globalIndex % 13 == 0 ? "LightBlue" : globalIndex % 11 == 0 ? "Gray" : globalIndex % 9 == 0 ? "Red" : globalIndex % 4 == 0 ? "Yellow" : "Green";
        var (x, y) = DefaultPosition(zone, noInZone);
        var rackNo = $"{zone}{noInZone:00}";
        return new RackDto
        {
            RackNo = rackNo,
            Zone = zone,
            Purpose = purpose,
            Status = status,
            ApplyStatus = status == "LightBlue" ? "已預約上架" : status == "Gray" ? "空櫃可申請" : "已上架",
            ApplyForm = status == "LightBlue" ? BuildReservedApplyForm(rackNo) : null,
            HealthPercent = status == "Gray" || status == "LightBlue" ? 0 : status == "Red" ? 20 : status == "Yellow" ? 72 : 98,
            RackOwner = PickCustodian(globalIndex),
            X = x,
            Y = y
        };
    }

    private static ApplyFormDto BuildReservedApplyForm(string rackNo) => new()
    {
        ApplyNo = $"RSV-20260601-{rackNo}",
        RackNo = rackNo,
        ULocation = "待審核分配",
        Applicant = "預約申請者",
        ApplicantDepartment = "申請單位待核定",
        AssetNo = "尚未上架",
        DeviceName = "預約上架伺服器",
        ExpectedInDate = "2026-06-05",
        Reason = "灰色空櫃已被預約上架，等待審核通過與實體上架。",
        Status = "已預約上架"
    };

    private static (double X, double Y) DefaultPosition(string zone, int no)
    {
        var rowY = zone switch { "A" => 18, "B" => 29, "C" => 40, "D" => 51, "E" => 62, "F" => 70, "G" => 78, "H" => 86, _ => 50 };
        var startX = 8.0;
        var step = 7.0;
        return (Math.Min(92, startX + (no - 1) * step), rowY);
    }

    public DeviceDto GetDevice(string rackNo, int u)
    {
        var rack = GetRack(rackNo);
        var autoStatus = ResolveDeviceStatusByRack(rack.Status, u);
        var manual = GetManualStatus(rack.RackNo, u);
        var status = manual?.IsManual == true ? manual.Status : autoStatus;
        var merge = GetMergeSettings(rack.RackNo);
        var isMerged = merge.IsMerged && merge.Units.Contains(u);
        var hid = $"HID-{rack.RackNo}-U{u:00}";
        return new DeviceDto
        {
            RackNo = rack.RackNo,
            U = u,
            Hid = hid,
            DeviceName = status == "Gray" || status == "LightBlue" ? string.Empty : $"{rack.RackNo}-U{u:00} 應用伺服器",
            Ip = status == "Gray" || status == "LightBlue" ? string.Empty : status == "Red" ? "斷網" : $"10.10.{Math.Abs(rack.RackNo.GetHashCode()) % 200}.{u}",
            NetworkType = status == "Gray" || status == "LightBlue" ? string.Empty : PickNetworkType(u),
            Status = status,
            HealthPercent = status == "Gray" || status == "LightBlue" ? 0 : status == "Red" ? 18 : status == "Yellow" ? 70 : 99,
            Custodian = status == "Gray" || status == "LightBlue" ? string.Empty : PickCustodian(u),
            OwnerDepartment = status == "Gray" || status == "LightBlue" ? string.Empty : PickDepartment(rack.Zone),
            IsMerged = isMerged,
            MergeMasterU = isMerged ? merge.MergeMasterU : 0,
            MergeGroupId = isMerged ? merge.MergeGroupId : string.Empty,
            Applicant = status == "Gray" || status == "LightBlue" ? string.Empty : PickApplicant(u),
            ApplicantDepartment = status == "Gray" || status == "LightBlue" ? string.Empty : PickApplicantDepartment(u),
            Parts = status == "Gray" || status == "LightBlue" ? new List<PartDto>() : BuildParts(status)
        };
    }

    private static string ResolveDeviceStatusByRack(string rackStatus, int u) => rackStatus switch
    {
        "Green" => "Green",
        "Red" => u % 6 == 0 || u % 11 == 0 ? "Red" : "Green",
        "Yellow" => u % 5 == 0 || u % 8 == 0 ? "Yellow" : "Green",
        "Gray" => "Gray",
        "LightBlue" => "LightBlue",
        _ => "Green"
    };

    public RackSysInfoDto GetSysInfo(string rackNo)
    {
        rackNo = string.IsNullOrWhiteSpace(rackNo) ? "DEFAULT" : rackNo.Trim();
        var sqlInfo = TryGetIntroRacksFromMssql(rackNo);
        if (sqlInfo != null) return new RackSysInfoDto { RackNo = rackNo, IntroRacks = sqlInfo };
        if (_sysInfo.TryGetValue(rackNo, out var info)) return new RackSysInfoDto { RackNo = rackNo, IntroRacks = info };
        return new RackSysInfoDto { RackNo = rackNo, IntroRacks = "機防盤點自動化系統" };
    }

    public RackSysInfoDto SaveSysInfo(string rackNo, string sysInfo, string modifiedBy = "系統", string clientIp = "")
    {
        rackNo = string.IsNullOrWhiteSpace(rackNo) ? "DEFAULT" : rackNo.Trim();
        sysInfo ??= string.Empty;
        var beforeInfo = GetSysInfo(rackNo).IntroRacks ?? string.Empty;
        _sysInfo[rackNo] = sysInfo;
        SaveSysInfoFile();
        TrySaveSysInfoToMssql(rackNo, sysInfo);
        WriteAuditLog("Rack", rackNo,
            JsonSerializer.Serialize(new { IntroRacks = beforeInfo }),
            JsonSerializer.Serialize(new { IntroRacks = sysInfo }),
            modifiedBy, clientIp);
        return new RackSysInfoDto { RackNo = rackNo, IntroRacks = sysInfo };
    }

    public RackSysInfoDto SaveRackOwner(string rackNo, string rackOwner, string modifiedBy = "系統", string clientIp = "")
    {
        rackNo = string.IsNullOrWhiteSpace(rackNo) ? "DEFAULT" : rackNo.Trim().ToUpperInvariant();
        rackOwner = (rackOwner ?? string.Empty).Trim();
        var before = _rackOwners.TryGetValue(rackNo, out var oldOwner) ? oldOwner : string.Empty;
        _rackOwners[rackNo] = rackOwner;
        SaveOwnerFile();
        TrySaveRackOwnerToMssql(rackNo, rackOwner);
        WriteAuditLog("RackOwner", rackNo,
            JsonSerializer.Serialize(new { RackOwner = before }),
            JsonSerializer.Serialize(new { RackOwner = rackOwner }),
            modifiedBy, clientIp);
        return new RackSysInfoDto { RackNo = rackNo, IntroRacks = rackOwner };
    }

    public RackMergeDto GetMergeSettings(string rackNo)
    {
        rackNo = string.IsNullOrWhiteSpace(rackNo) ? "DEFAULT" : rackNo.Trim().ToUpperInvariant();
        var sql = TryGetMergeSettingsFromMssql(rackNo);
        if (sql != null) return sql;
        if (_mergeSettings.TryGetValue(rackNo, out var item)) return item;
        return new RackMergeDto { RackNo = rackNo, IsMerged = false, Units = new List<int>(), MergeMasterU = 0, MergeGroupId = string.Empty };
    }

    public RackMergeDto SaveMergeSettings(RackMergeSaveRequest request, string modifiedBy = "系統", string clientIp = "")
    {
        var rackNo = string.IsNullOrWhiteSpace(request.RackNo) ? "DEFAULT" : request.RackNo.Trim().ToUpperInvariant();
        var units = (request.Units ?? new List<int>()).Where(x => x >= 1 && x <= RackUCount).Distinct().OrderBy(x => x).ToList();
        var isMerged = request.IsMerged && units.Count > 1;
        var dto = new RackMergeDto
        {
            RackNo = rackNo,
            IsMerged = isMerged,
            Units = isMerged ? units : new List<int>(),
            MergeMasterU = isMerged ? units.Min() : 0,
            MergeGroupId = isMerged ? $"{rackNo}-MG-{units.Min():00}-{units.Max():00}" : string.Empty
        };
        var before = GetMergeSettings(rackNo);
        _mergeSettings[rackNo] = dto;
        SaveMergeFile();
        TrySaveMergeSettingsToMssql(dto);
        WriteAuditLog("RackMerge", rackNo, JsonSerializer.Serialize(before), JsonSerializer.Serialize(dto), modifiedBy, clientIp);
        return dto;
    }

    public IReadOnlyList<RackManualStatusDto> GetManualStatuses(string rackNo)
    {
        rackNo = string.IsNullOrWhiteSpace(rackNo) ? "DEFAULT" : rackNo.Trim().ToUpperInvariant();
        var sql = TryGetManualStatusesFromMssql(rackNo);
        if (sql.Count > 0) return sql;
        return _manualStatuses.Values
            .Where(x => string.Equals(x.RackNo, rackNo, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(x => x.U)
            .ToList();
    }

    public RackManualStatusDto SaveManualStatus(RackManualStatusSaveRequest request, string modifiedBy = "系統", string clientIp = "")
    {
        var rackNo = string.IsNullOrWhiteSpace(request.RackNo) ? "DEFAULT" : request.RackNo.Trim().ToUpperInvariant();
        var u = Math.Clamp(request.U, 1, RackUCount);
        var status = NormalizeRackColor(request.Status);
        var dto = new RackManualStatusDto
        {
            RackNo = rackNo,
            U = u,
            Status = status,
            IsManual = request.IsManual,
            UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        };
        var key = $"{rackNo}|{u}";
        var before = _manualStatuses.TryGetValue(key, out var old) ? JsonSerializer.Serialize(old) : "{}";
        if (dto.IsManual) _manualStatuses[key] = dto; else _manualStatuses.TryRemove(key, out _);
        SaveManualStatusFile();
        TrySaveManualStatusToMssql(dto);
        WriteAuditLog("RackManualStatus", key, before, JsonSerializer.Serialize(dto), modifiedBy, clientIp);
        return dto;
    }

    private RackManualStatusDto? GetManualStatus(string rackNo, int u)
    {
        var key = $"{rackNo.Trim().ToUpperInvariant()}|{u}";
        var sql = TryGetManualStatusesFromMssql(rackNo).FirstOrDefault(x => x.U == u && x.IsManual);
        if (sql != null) return sql;
        return _manualStatuses.TryGetValue(key, out var dto) && dto.IsManual ? dto : null;
    }

    public RackSearchResultDto Search(string? rackNo, string? assetNo)
    {
        rackNo = (rackNo ?? string.Empty).Trim().ToUpperInvariant();
        assetNo = (assetNo ?? string.Empty).Trim().ToUpperInvariant();

        if (!string.IsNullOrWhiteSpace(assetNo))
        {
            var sql = TrySearchDeviceFromMssql(assetNo);
            if (sql != null) return sql;

            var parsed = TryParseAssetNo(assetNo);
            if (parsed != null) return parsed;
        }

        if (!string.IsNullOrWhiteSpace(rackNo))
        {
            var rack = GetRacks().FirstOrDefault(x => string.Equals(x.RackNo, rackNo, StringComparison.OrdinalIgnoreCase));
            if (rack != null) return new RackSearchResultDto { Found = true, RackNo = rack.RackNo, U = 1, AssetNo = assetNo, Message = "已找到機櫃，預設定位 U01。" };
        }

        return new RackSearchResultDto { Found = false, RackNo = rackNo, U = 1, AssetNo = assetNo, Message = "查無符合的機櫃代號或伺服器財產編號。" };
    }

    private void LoadPositionFile()
    {
        try
        {
            if (!File.Exists(_positionFile)) return;
            var data = JsonSerializer.Deserialize<List<RackPositionDto>>(File.ReadAllText(_positionFile)) ?? new();
            foreach (var p in data) _positions[p.RackNo] = p;
        }
        catch { /* 座標檔毀損時不阻斷 API 啟動 */ }
    }

    private void SavePositionFile()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_positionFile)!);
        File.WriteAllText(_positionFile, JsonSerializer.Serialize(_positions.Values.OrderBy(x => x.RackNo), new JsonSerializerOptions { WriteIndented = true }));
    }

    private void LoadSysInfoFile()
    {
        try
        {
            if (!File.Exists(_sysInfoFile)) return;
            var data = JsonSerializer.Deserialize<List<RackSysInfoDto>>(File.ReadAllText(_sysInfoFile)) ?? new();
            foreach (var p in data) _sysInfo[p.RackNo] = p.IntroRacks;
        }
        catch { }
    }

    private void SaveSysInfoFile()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_sysInfoFile)!);
        var data = _sysInfo.Select(x => new RackSysInfoDto { RackNo = x.Key, IntroRacks = x.Value }).OrderBy(x => x.RackNo).ToList();
        File.WriteAllText(_sysInfoFile, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
    }


    private void LoadOwnerFile()
    {
        try
        {
            if (!File.Exists(_ownerFile)) return;
            var data = JsonSerializer.Deserialize<List<RackSysInfoDto>>(File.ReadAllText(_ownerFile)) ?? new();
            foreach (var p in data) _rackOwners[p.RackNo] = p.IntroRacks;
        }
        catch { }
    }

    private void SaveOwnerFile()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_ownerFile)!);
        var data = _rackOwners.Select(x => new RackSysInfoDto { RackNo = x.Key, IntroRacks = x.Value }).OrderBy(x => x.RackNo).ToList();
        File.WriteAllText(_ownerFile, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
    }

    private void LoadMergeFile()
    {
        try
        {
            if (!File.Exists(_mergeFile)) return;
            var data = JsonSerializer.Deserialize<List<RackMergeDto>>(File.ReadAllText(_mergeFile)) ?? new();
            foreach (var p in data) if (!string.IsNullOrWhiteSpace(p.RackNo)) _mergeSettings[p.RackNo] = p;
        }
        catch { }
    }

    private void SaveMergeFile()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_mergeFile)!);
        var data = _mergeSettings.Values.OrderBy(x => x.RackNo).ToList();
        File.WriteAllText(_mergeFile, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
    }

    private void LoadManualStatusFile()
    {
        try
        {
            if (!File.Exists(_manualStatusFile)) return;
            var data = JsonSerializer.Deserialize<List<RackManualStatusDto>>(File.ReadAllText(_manualStatusFile)) ?? new();
            foreach (var item in data)
            {
                if (!string.IsNullOrWhiteSpace(item.RackNo) && item.U >= 1 && item.U <= RackUCount && item.IsManual)
                    _manualStatuses[$"{item.RackNo.Trim().ToUpperInvariant()}|{item.U}"] = item;
            }
        }
        catch { }
    }

    private void SaveManualStatusFile()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_manualStatusFile)!);
        var data = _manualStatuses.Values.OrderBy(x => x.RackNo).ThenBy(x => x.U).ToList();
        File.WriteAllText(_manualStatusFile, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
    }


    private MapConfigDto? TryGetMapConfigFromMssql()
    {
        var connStr = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr)) return null;
        try
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
IF OBJECT_ID('dbo.DcimMapConfig','U') IS NULL
    SELECT TOP 0 CAST('' AS NVARCHAR(200)) MapName;
ELSE
    SELECT TOP 1
           ISNULL(MapName, N'機房櫃位2D配置圖') AS MapName,
           ISNULL(ScaleRatio, 1.0) AS ScaleRatio,
           ISNULL(ImagePath, N'/images/room-layout-base.jpg') AS ImagePath,
           CONVERT(NVARCHAR(19), ISNULL(UpdatedAt, GETDATE()), 120) AS UpdatedAt
    FROM dbo.DcimMapConfig
    ORDER BY ISNULL(UpdatedAt, '1900-01-01') DESC;";
            using var rd = cmd.ExecuteReader();
            if (!rd.Read()) return null;
            return new MapConfigDto
            {
                MapName = Convert.ToString(rd["MapName"]) ?? "機房櫃位2D配置圖",
                ScaleRatio = Convert.ToDouble(rd["ScaleRatio"]),
                ImagePath = Convert.ToString(rd["ImagePath"]) ?? "/images/room-layout-base.jpg",
                UpdatedAt = Convert.ToString(rd["UpdatedAt"]) ?? string.Empty
            };
        }
        catch { return null; }
    }

    private void TrySaveMapConfigToMssql(MapConfigDto config)
    {
        var connStr = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr)) return;
        try
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
IF OBJECT_ID('dbo.DcimMapConfig','U') IS NOT NULL
BEGIN
    INSERT INTO dbo.DcimMapConfig(MapName, ScaleRatio, ImagePath, UpdatedAt)
    VALUES(@MapName, @ScaleRatio, @ImagePath, GETDATE());
END";
            cmd.Parameters.AddWithValue("@MapName", config.MapName);
            cmd.Parameters.AddWithValue("@ScaleRatio", config.ScaleRatio);
            cmd.Parameters.AddWithValue("@ImagePath", config.ImagePath);
            cmd.ExecuteNonQuery();
        }
        catch { }
    }

    private List<RackDto>? TryLoadRacksFromMssql()
    {
        var connStr = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr)) return null;
        try
        {
            var list = new List<RackDto>();
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
IF OBJECT_ID('dbo.RacksMaster','U') IS NULL
    SELECT TOP 0 CAST('' AS NVARCHAR(20)) RackNo;
ELSE
BEGIN
    IF COL_LENGTH('dbo.RacksMaster','IntroRacks') IS NULL ALTER TABLE dbo.RacksMaster ADD IntroRacks NVARCHAR(MAX) NULL;
    IF COL_LENGTH('dbo.RacksMaster','gisX') IS NULL ALTER TABLE dbo.RacksMaster ADD gisX FLOAT NULL;
    IF COL_LENGTH('dbo.RacksMaster','gisY') IS NULL ALTER TABLE dbo.RacksMaster ADD gisY FLOAT NULL;
    IF COL_LENGTH('dbo.RacksMaster','rackColor') IS NULL ALTER TABLE dbo.RacksMaster ADD rackColor NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.RacksMaster','applyStatus') IS NULL ALTER TABLE dbo.RacksMaster ADD applyStatus NVARCHAR(50) NULL;
    IF COL_LENGTH('dbo.RacksMaster','RackOwner') IS NULL ALTER TABLE dbo.RacksMaster ADD RackOwner NVARCHAR(100) NULL;

    SELECT RackNo,
           ISNULL(IntroRacks, N'機防盤點自動化系統') AS IntroRacks,
           ISNULL(gisX, 50) AS gisX,
           ISNULL(gisY, 50) AS gisY,
           ISNULL(rackColor, N'Green') AS rackColor,
           ISNULL(applyStatus, N'已上架') AS applyStatus,
           ISNULL(RackOwner, N'') AS RackOwner
    FROM dbo.RacksMaster
    WHERE RackNo IS NOT NULL AND RackNo <> ''
    ORDER BY RackNo;
END";
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                var rackNo = Convert.ToString(rd["RackNo"]) ?? string.Empty;
                if (string.IsNullOrWhiteSpace(rackNo)) continue;
                var status = NormalizeRackColor(Convert.ToString(rd["rackColor"]));
                list.Add(new RackDto
                {
                    RackNo = rackNo,
                    Zone = rackNo[..1].ToUpperInvariant(),
                    Purpose = PickDepartment(rackNo[..1].ToUpperInvariant()),
                    IntroRacks = Convert.ToString(rd["IntroRacks"]) ?? string.Empty,
                    X = Convert.ToDouble(rd["gisX"]),
                    Y = Convert.ToDouble(rd["gisY"]),
                    Status = status,
                    ApplyStatus = Convert.ToString(rd["applyStatus"]) ?? string.Empty,
                    RackOwner = Convert.ToString(rd["RackOwner"]) ?? string.Empty,
                    HealthPercent = status == "Gray" || status == "LightBlue" ? 0 : status == "Red" ? 20 : status == "Yellow" ? 72 : 98,
                    ApplyForm = status == "LightBlue" ? BuildReservedApplyForm(rackNo) : null
                });
            }
            return list;
        }
        catch { return null; }
    }

    private string? TryGetIntroRacksFromMssql(string rackNo)
    {
        var connStr = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr)) return null;
        try
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
IF OBJECT_ID('dbo.RacksMaster','U') IS NOT NULL AND COL_LENGTH('dbo.RacksMaster','IntroRacks') IS NOT NULL
    SELECT IntroRacks FROM dbo.RacksMaster WHERE RackNo=@RackNo;";
            cmd.Parameters.AddWithValue("@RackNo", rackNo);
            var value = cmd.ExecuteScalar();
            return value == null || value == DBNull.Value ? null : Convert.ToString(value);
        }
        catch { return null; }
    }

    private static string NormalizeRackColor(string? color) => (color ?? "Green").Trim().ToLowerInvariant() switch
    {
        "red" or "紅色" => "Red",
        "yellow" or "黃色" => "Yellow",
        "gray" or "grey" or "灰色" => "Gray",
        "lightblue" or "淺藍色" or "reserved" => "LightBlue",
        _ => "Green"
    };

    private void TrySaveSysInfoToMssql(string rackNo, string sysInfo)
    {
        var connStr = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr)) return;
        try
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
IF COL_LENGTH('dbo.RacksMaster','IntroRacks') IS NULL
BEGIN
    IF OBJECT_ID('dbo.RacksMaster','U') IS NOT NULL ALTER TABLE dbo.RacksMaster ADD IntroRacks NVARCHAR(MAX) NULL;
END
IF OBJECT_ID('dbo.RacksMaster','U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.RacksMaster WHERE RackNo=@RackNo)
        INSERT INTO dbo.RacksMaster(RackNo, IntroRacks) VALUES(@RackNo, @SysInfo);
    ELSE
        UPDATE dbo.RacksMaster SET IntroRacks=@SysInfo WHERE RackNo=@RackNo;
END";
            cmd.Parameters.AddWithValue("@RackNo", rackNo);
            cmd.Parameters.AddWithValue("@SysInfo", sysInfo);
            cmd.ExecuteNonQuery();
        }
        catch { }
    }

    private void TrySaveRackOwnerToMssql(string rackNo, string rackOwner)
    {
        var connStr = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr)) return;
        try
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
IF OBJECT_ID('dbo.RacksMaster','U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.RacksMaster','RackOwner') IS NULL ALTER TABLE dbo.RacksMaster ADD RackOwner NVARCHAR(100) NULL;
    IF NOT EXISTS (SELECT 1 FROM dbo.RacksMaster WHERE RackNo=@RackNo)
        INSERT INTO dbo.RacksMaster(RackNo, RackOwner) VALUES(@RackNo, @RackOwner);
    ELSE
        UPDATE dbo.RacksMaster SET RackOwner=@RackOwner WHERE RackNo=@RackNo;
END";
            cmd.Parameters.AddWithValue("@RackNo", rackNo);
            cmd.Parameters.AddWithValue("@RackOwner", rackOwner);
            cmd.ExecuteNonQuery();
        }
        catch { }
    }

    private RackMergeDto? TryGetMergeSettingsFromMssql(string rackNo)
    {
        var connStr = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr)) return null;
        try
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
IF OBJECT_ID('dbo.RackServerMerge','U') IS NULL
    SELECT TOP 0 CAST(0 AS INT) UNo;
ELSE
    SELECT UNo, IsMerged, MergeMasterU, MergeGroupId
    FROM dbo.RackServerMerge
    WHERE RackNo=@RackNo AND IsMerged=1
    ORDER BY UNo;";
            cmd.Parameters.AddWithValue("@RackNo", rackNo);
            using var rd = cmd.ExecuteReader();
            var units = new List<int>();
            var master = 0;
            var group = string.Empty;
            while (rd.Read())
            {
                units.Add(Convert.ToInt32(rd["UNo"]));
                master = Convert.ToInt32(rd["MergeMasterU"]);
                group = Convert.ToString(rd["MergeGroupId"]) ?? string.Empty;
            }
            if (units.Count == 0) return null;
            return new RackMergeDto { RackNo = rackNo, IsMerged = true, Units = units, MergeMasterU = master, MergeGroupId = group };
        }
        catch { return null; }
    }

    private void TrySaveMergeSettingsToMssql(RackMergeDto dto)
    {
        var connStr = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr)) return;
        try
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
IF OBJECT_ID('dbo.RackServerMerge','U') IS NULL
BEGIN
    CREATE TABLE dbo.RackServerMerge(
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,
        RackNo NVARCHAR(20) NOT NULL,
        UNo INT NOT NULL,
        IsMerged BIT NOT NULL DEFAULT 0,
        MergeMasterU INT NULL,
        MergeGroupId NVARCHAR(50) NULL,
        UpdatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
    );
END
DELETE FROM dbo.RackServerMerge WHERE RackNo=@RackNo;";
            cmd.Parameters.AddWithValue("@RackNo", dto.RackNo);
            cmd.ExecuteNonQuery();
            if (!dto.IsMerged) return;
            foreach (var u in dto.Units)
            {
                using var ins = conn.CreateCommand();
                ins.CommandText = @"INSERT INTO dbo.RackServerMerge(RackNo, UNo, IsMerged, MergeMasterU, MergeGroupId, UpdatedAt)
VALUES(@RackNo, @UNo, 1, @MasterU, @GroupId, SYSDATETIME());";
                ins.Parameters.AddWithValue("@RackNo", dto.RackNo);
                ins.Parameters.AddWithValue("@UNo", u);
                ins.Parameters.AddWithValue("@MasterU", dto.MergeMasterU);
                ins.Parameters.AddWithValue("@GroupId", dto.MergeGroupId);
                ins.ExecuteNonQuery();
            }
        }
        catch { }
    }

    private List<RackManualStatusDto> TryGetManualStatusesFromMssql(string rackNo)
    {
        var connStr = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr)) return new List<RackManualStatusDto>();
        try
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
IF OBJECT_ID('dbo.RackManualStatus','U') IS NULL
    SELECT TOP 0 CAST('' AS NVARCHAR(20)) RackNo;
ELSE
    SELECT RackNo, UNo, Status, IsManual, CONVERT(NVARCHAR(19), UpdatedAt, 120) AS UpdatedAt
    FROM dbo.RackManualStatus
    WHERE RackNo=@RackNo AND IsManual=1
    ORDER BY UNo DESC;";
            cmd.Parameters.AddWithValue("@RackNo", rackNo.Trim().ToUpperInvariant());
            using var rd = cmd.ExecuteReader();
            var list = new List<RackManualStatusDto>();
            while (rd.Read())
            {
                list.Add(new RackManualStatusDto
                {
                    RackNo = Convert.ToString(rd["RackNo"]) ?? rackNo,
                    U = Convert.ToInt32(rd["UNo"]),
                    Status = NormalizeRackColor(Convert.ToString(rd["Status"])),
                    IsManual = Convert.ToBoolean(rd["IsManual"]),
                    UpdatedAt = Convert.ToString(rd["UpdatedAt"]) ?? string.Empty
                });
            }
            return list;
        }
        catch { return new List<RackManualStatusDto>(); }
    }

    private void TrySaveManualStatusToMssql(RackManualStatusDto dto)
    {
        var connStr = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr)) return;
        try
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
IF OBJECT_ID('dbo.RackManualStatus','U') IS NULL
BEGIN
    CREATE TABLE dbo.RackManualStatus(
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,
        RackNo NVARCHAR(20) NOT NULL,
        UNo INT NOT NULL,
        Status NVARCHAR(30) NOT NULL DEFAULT N'Green',
        IsManual BIT NOT NULL DEFAULT 1,
        UpdatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
        UpdatedBy NVARCHAR(100) NULL
    );
    CREATE INDEX IX_RackManualStatus_RackNo_UNo ON dbo.RackManualStatus(RackNo, UNo);
END
IF EXISTS (SELECT 1 FROM dbo.RackManualStatus WHERE RackNo=@RackNo AND UNo=@UNo)
    UPDATE dbo.RackManualStatus SET Status=@Status, IsManual=@IsManual, UpdatedAt=SYSDATETIME() WHERE RackNo=@RackNo AND UNo=@UNo;
ELSE
    INSERT INTO dbo.RackManualStatus(RackNo, UNo, Status, IsManual, UpdatedAt) VALUES(@RackNo, @UNo, @Status, @IsManual, SYSDATETIME());";
            cmd.Parameters.AddWithValue("@RackNo", dto.RackNo);
            cmd.Parameters.AddWithValue("@UNo", dto.U);
            cmd.Parameters.AddWithValue("@Status", dto.Status);
            cmd.Parameters.AddWithValue("@IsManual", dto.IsManual);
            cmd.ExecuteNonQuery();
        }
        catch { }
    }

    private void TrySavePositionsToMssql(IEnumerable<RackPositionDto> positions)
    {
        var connStr = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr)) return;
        try
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            foreach (var p in positions)
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
IF OBJECT_ID('dbo.DcimRackPosition','U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.DcimRackPosition WHERE RackNo=@RackNo)
        INSERT INTO dbo.DcimRackPosition(RackNo, PositionX, PositionY, UpdatedAt) VALUES(@RackNo, @X, @Y, SYSUTCDATETIME());
    ELSE
        UPDATE dbo.DcimRackPosition SET PositionX=@X, PositionY=@Y, UpdatedAt=SYSUTCDATETIME() WHERE RackNo=@RackNo;
END
IF OBJECT_ID('dbo.RacksMaster','U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.RacksMaster','gisX') IS NULL ALTER TABLE dbo.RacksMaster ADD gisX FLOAT NULL;
    IF COL_LENGTH('dbo.RacksMaster','gisY') IS NULL ALTER TABLE dbo.RacksMaster ADD gisY FLOAT NULL;
    IF NOT EXISTS (SELECT 1 FROM dbo.RacksMaster WHERE RackNo=@RackNo)
        INSERT INTO dbo.RacksMaster(RackNo, gisX, gisY) VALUES(@RackNo, @X, @Y);
    ELSE
        UPDATE dbo.RacksMaster SET gisX=@X, gisY=@Y WHERE RackNo=@RackNo;
END";
                cmd.Parameters.AddWithValue("@RackNo", p.RackNo);
                cmd.Parameters.AddWithValue("@X", p.X);
                cmd.Parameters.AddWithValue("@Y", p.Y);
                cmd.ExecuteNonQuery();
            }
        }
        catch
        {
            // 離線 Demo 或未建表時改用本機 JSON；不影響前端互動。
        }
    }

    private static List<PartDto> BuildParts(string status) => new()
    {
        new() { PartName="CPU", Status=status == "Gray" ? "尚可申請" : status == "Red" ? "斷網連動待查" : "正常", LastReplaceTime="2026-04-12" },
        new() { PartName="RAM", Status=status == "Gray" ? "尚可申請" : status == "Yellow" ? "更新途中" : "正常", LastReplaceTime="2026-03-18" },
        new() { PartName="Disk", Status=status == "Gray" ? "尚可申請" : status == "Red" ? "待更新" : "正常", LastReplaceTime="2026-02-22" },
        new() { PartName="Power", Status=status == "Gray" ? "尚可申請" : "正常", LastReplaceTime="2026-01-09" }
    };

    private RackSearchResultDto? TrySearchDeviceFromMssql(string assetNo)
    {
        var connStr = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr)) return null;
        try
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
IF OBJECT_ID('dbo.Servers','U') IS NOT NULL
    SELECT TOP 1 RackNo, UNo, AssetNo FROM dbo.Servers WHERE AssetNo=@AssetNo OR Hid=@AssetNo
ELSE IF OBJECT_ID('dbo.Devices','U') IS NOT NULL
    SELECT TOP 1 RackNo, UNo, AssetNo FROM dbo.Devices WHERE AssetNo=@AssetNo OR Hid=@AssetNo;";
            cmd.Parameters.AddWithValue("@AssetNo", assetNo);
            using var rd = cmd.ExecuteReader();
            if (!rd.Read()) return null;
            return new RackSearchResultDto
            {
                Found = true,
                RackNo = Convert.ToString(rd["RackNo"]) ?? string.Empty,
                U = Convert.ToInt32(rd["UNo"]),
                AssetNo = Convert.ToString(rd["AssetNo"]) ?? assetNo,
                Message = "已由 MSSQL 伺服器資料定位。"
            };
        }
        catch { return null; }
    }

    private static RackSearchResultDto? TryParseAssetNo(string assetNo)
    {
        var parts = assetNo.Replace("_", "-").Split('-', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var rack = parts.FirstOrDefault(x => x.Length == 3 && char.IsLetter(x[0]) && char.IsDigit(x[1]) && char.IsDigit(x[2]));
        var uPart = parts.FirstOrDefault(x => x.StartsWith("U", StringComparison.OrdinalIgnoreCase) && int.TryParse(x[1..], out _));
        if (rack == null || uPart == null) return null;
        var u = int.Parse(uPart[1..]);
        return new RackSearchResultDto { Found = true, RackNo = rack.ToUpperInvariant(), U = Math.Clamp(u, 1, RackUCount), AssetNo = assetNo, Message = "已由財產編號格式定位。" };
    }

    private void WriteAuditLog(string objectType, string objectId, string beforeState, string afterState, string modifiedBy, string clientIp)
    {
        var connStr = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr)) return;
        try
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
IF OBJECT_ID('dbo.RackAuditLog','U') IS NULL
BEGIN
    CREATE TABLE dbo.RackAuditLog(
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,
        ObjectType NVARCHAR(50) NOT NULL,
        ObjectId NVARCHAR(100) NOT NULL,
        BeforeState NVARCHAR(MAX) NULL,
        AfterState NVARCHAR(MAX) NULL,
        ModifiedBy NVARCHAR(100) NULL,
        ModifiedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
        ClientIp NVARCHAR(64) NULL
    );
END
INSERT INTO dbo.RackAuditLog(ObjectType,ObjectId,BeforeState,AfterState,ModifiedBy,ModifiedAt,ClientIp)
VALUES(@ObjectType,@ObjectId,@BeforeState,@AfterState,@ModifiedBy,SYSDATETIME(),@ClientIp);";
            cmd.Parameters.AddWithValue("@ObjectType", objectType);
            cmd.Parameters.AddWithValue("@ObjectId", objectId);
            cmd.Parameters.AddWithValue("@BeforeState", beforeState);
            cmd.Parameters.AddWithValue("@AfterState", afterState);
            cmd.Parameters.AddWithValue("@ModifiedBy", string.IsNullOrWhiteSpace(modifiedBy) ? "系統" : modifiedBy);
            cmd.Parameters.AddWithValue("@ClientIp", clientIp ?? string.Empty);
            cmd.ExecuteNonQuery();
        }
        catch { }
    }

    private static string PickNetworkType(int u) => u % 3 == 0 ? "專網" : u % 3 == 1 ? "軍網" : "民網";
    private static string PickCustodian(int u) => u % 3 == 0 ? "林志偉" : u % 3 == 1 ? "王小明" : "陳美玲";
    private static string PickDepartment(string zone) => zone switch
    {
        "A" => "資料中心-網路交換器維運組",
        "B" or "C" => "非通X室申請單位",
        "D" or "E" or "F" => "通X室機房管理單位",
        "G" or "H" => "上櫃前測試區",
        _ => "資料中心-機房管理科"
    };
    private static string PickApplicant(int u) => u % 2 == 0 ? "黃雅婷" : "張國銘";
    private static string PickApplicantDepartment(int u) => u % 2 == 0 ? "資訊處-應用系統科" : "資料中心-基礎設施科";
}
