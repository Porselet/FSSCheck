using System.Data;
using System.Globalization;

namespace MashaExcel;

public class TableBuilderService
{
    public DataTable BuildTypedDataTable(List<string> headers, List<ExcelRow> rows)
    {
        var dt = new DataTable();
        var colTypes = new Type[headers.Count];

        for (int c = 0; c < headers.Count; c++)
        {
            string header = headers[c];
            var nonEmpty = rows
                .Select(r => r[header])
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .ToList();

            if (nonEmpty.Count > 0 && nonEmpty.All(v => DateParser.TryParseDate(v, out _)))
                colTypes[c] = typeof(DateTime);
            else if (nonEmpty.Count > 0 && nonEmpty.All(v => TryParseDecimal(v, out _)))
                colTypes[c] = typeof(decimal);
            else
                colTypes[c] = typeof(string);

            dt.Columns.Add(header, colTypes[c]);
        }

        foreach (var row in rows)
        {
            var dr = dt.NewRow();
            for (int c = 0; c < headers.Count; c++)
            {
                string raw = row[headers[c]];
                if (string.IsNullOrWhiteSpace(raw))
                    dr[c] = DBNull.Value;
                else if (colTypes[c] == typeof(DateTime) && DateParser.TryParseDate(raw, out var d))
                    dr[c] = d;
                else if (colTypes[c] == typeof(decimal) && TryParseDecimal(raw, out var m))
                    dr[c] = m;
                else
                    dr[c] = raw;
            }
            dt.Rows.Add(dr);
        }

        return dt;
    }

    private static bool TryParseDecimal(string input, out decimal value)
    {
        string normalized = input
            .Trim()
            .Replace(" ", "")
            .Replace("\u00A0", "")
            .Replace(',', '.');

        return decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
    }
}
