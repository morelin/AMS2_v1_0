// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using System.IO.Compression;
using System.Text;
using DCIM.Api.Models;

namespace DCIM.Api.Services;

public interface IInventoryExcelService
{
    byte[] BuildRackInventoryWorkbook(IReadOnlyList<RackDto> racks, Func<string, int, DeviceDto> deviceResolver);
}

public sealed class InventoryExcelService : IInventoryExcelService
{
    public byte[] BuildRackInventoryWorkbook(IReadOnlyList<RackDto> racks, Func<string, int, DeviceDto> deviceResolver)
    {
        var rows = new List<string[]>
        {
            new[] { "盤點日期", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") },
            Array.Empty<string>(),
            new[] { "機櫃號", "U位", "HID", "設備名稱", "IP", "網路類型", "狀態", "健康百分比", "保管人", "所屬單位", "零件BOM", "上次更換時間" }
        };
        foreach (var rack in racks.OrderBy(x => x.RackNo))
        {
            for (var u = 1; u <= 42; u++)
            {
                var d = deviceResolver(rack.RackNo, u);
                rows.Add(new[]
                {
                    rack.RackNo,
                    $"U{u:00}",
                    d.Hid,
                    d.DeviceName,
                    d.Ip,
                    d.NetworkType,
                    d.Status,
                    d.HealthPercent.ToString(),
                    d.Custodian,
                    d.OwnerDepartment,
                    string.Join("；", d.Parts.Select(p => $"{p.PartName}:{p.Status}")),
                    string.Join("；", d.Parts.Select(p => $"{p.PartName}:{p.LastReplaceTime}"))
                });
            }
        }
        return BuildXlsx(rows);
    }

    private static byte[] BuildXlsx(IReadOnlyList<string[]> rows)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            Add(zip, "[Content_Types].xml", """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/></Types>
""");
            Add(zip, "_rels/.rels", """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>
""");
            Add(zip, "xl/_rels/workbook.xml.rels", """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/></Relationships>
""");
            Add(zip, "xl/workbook.xml", """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="機房盤點表" sheetId="1" r:id="rId1"/></sheets></workbook>
""");
            Add(zip, "xl/styles.xml", """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><fonts count="2"><font><sz val="12"/><name val="標楷體"/></font><font><b/><sz val="12"/><name val="標楷體"/></font></fonts><fills count="1"><fill><patternFill patternType="none"/></fill></fills><borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders><cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs><cellXfs count="2"><xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/><xf numFmtId="0" fontId="1" fillId="0" borderId="0" xfId="0" applyFont="1"/></cellXfs></styleSheet>
""");
            Add(zip, "xl/worksheets/sheet1.xml", BuildSheetXml(rows));
        }
        return ms.ToArray();
    }

    private static string BuildSheetXml(IReadOnlyList<string[]> rows)
    {
        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"3\" topLeftCell=\"A4\" activePane=\"bottomLeft\" state=\"frozen\"/></sheetView></sheetViews><cols>");
        for (var c = 1; c <= 12; c++) sb.Append($"<col min=\"{c}\" max=\"{c}\" width=\"18\" customWidth=\"1\"/>");
        sb.Append("</cols><sheetData>");
        for (var r = 0; r < rows.Count; r++)
        {
            sb.Append($"<row r=\"{r + 1}\">");
            var row = rows[r];
            for (var c = 0; c < row.Length; c++)
            {
                var cell = ColumnName(c + 1) + (r + 1);
                var style = r == 2 ? " s=\"1\"" : string.Empty;
                sb.Append($"<c r=\"{cell}\" t=\"inlineStr\"{style}><is><t>{Xml(row[c])}</t></is></c>");
            }
            sb.Append("</row>");
        }
        sb.Append("</sheetData><autoFilter ref=\"A3:L3\"/></worksheet>");
        return sb.ToString();
    }

    private static string ColumnName(int index)
    {
        var name = string.Empty;
        while (index > 0)
        {
            var rem = (index - 1) % 26;
            name = (char)('A' + rem) + name;
            index = (index - rem - 1) / 26;
        }
        return name;
    }

    private static string Xml(string? value) => System.Security.SecurityElement.Escape(value ?? string.Empty) ?? string.Empty;
    private static void Add(ZipArchive zip, string path, string content)
    {
        var entry = zip.CreateEntry(path, CompressionLevel.Fastest);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content.TrimStart());
    }
}
