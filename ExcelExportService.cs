using System.Data;
using System.IO;
using ClosedXML.Excel;

namespace MashaExcel;

public class ExcelExportService
{
    public string BuildDefaultFileName(string number, AppSettings settings)
    {
        var parts = new List<string> { SanitizeFilePart(number) };

        foreach (var f in settings.Filters)
        {
            string opWord = f.Operator switch
            {
                "=" => "равно",
                "!=" => "не",
                ">" => "больше",
                "<" => "меньше",
                ">=" => "от",
                "<=" => "до",
                "содержит" => "сод",
                "не содержит" => "не_сод",
                _ => f.Operator
            };

            string val = string.IsNullOrEmpty(f.Value) ? "пусто" : f.Value;
            parts.Add($"{SanitizeFilePart(f.Column)}_{opWord}_{SanitizeFilePart(val)}");
        }

        if (settings.RemoveDuplicates && !string.IsNullOrEmpty(settings.DeduplicateColumn))
        {
            parts.Add($"уник_{SanitizeFilePart(settings.DeduplicateColumn)}");
        }

        string combined = string.Join("_", parts.Where(p => !string.IsNullOrEmpty(p)));
        if (combined.Length > 120)
            combined = combined[..120].TrimEnd('_');

        return $"{combined}.xlsx";
    }

    public void ExportDataTable(DataTable table, string filePath)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Выгрузка");

        for (int c = 0; c < table.Columns.Count; c++)
        {
            var cell = ws.Cell(1, c + 1);
            cell.Value = table.Columns[c].ColumnName;
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#E5E7EB");
        }

        for (int r = 0; r < table.Rows.Count; r++)
        {
            for (int c = 0; c < table.Columns.Count; c++)
            {
                object val = table.Rows[r][c];
                var cell = ws.Cell(r + 2, c + 1);

                if (val == DBNull.Value || val == null)
                {
                    cell.Value = string.Empty;
                }
                else if (val is DateTime dt)
                {
                    cell.Value = dt;
                    cell.Style.DateFormat.Format = "dd.MM.yyyy";
                }
                else if (val is decimal dec)
                {
                    cell.Value = dec;
                }
                else
                {
                    cell.Value = val.ToString();
                }
            }
        }

        ws.SheetView.FreezeRows(1);
        ws.Columns().AdjustToContents();
        wb.SaveAs(filePath);
    }

    private static string SanitizeFilePart(string text)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(text.Trim().Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray());
        return cleaned.Replace(' ', '_');
    }
}
