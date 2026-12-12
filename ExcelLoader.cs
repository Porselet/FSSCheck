using System.IO;
using ClosedXML.Excel;

namespace MashaExcel;

public static class ExcelLoader
{
    public static ExcelTable Load(string filePath)
    {
        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var workbook = new XLWorkbook(stream);

        var worksheet = workbook.Worksheet(1);
        var range = worksheet.RangeUsed();

        var table = new ExcelTable
        {
            FileName = Path.GetFileName(filePath)
        };

        if (range == null) return table;

        var headerRow = range.FirstRow();
        int colCount = range.ColumnCount();

        for (int c = 1; c <= colCount; c++)
        {
            string rawHeader = headerRow.Cell(c).GetFormattedString().Trim();
            if (string.IsNullOrEmpty(rawHeader))
                rawHeader = $"Столбец_{c}";

            string uniqueHeader = rawHeader;
            int suffix = 2;
            while (table.Headers.Contains(uniqueHeader))
            {
                uniqueHeader = $"{rawHeader}_{suffix++}";
            }

            table.Headers.Add(uniqueHeader);
        }

        foreach (var row in range.RowsUsed().Skip(1))
        {
            var excelRow = new ExcelRow
            {
                RowNumber = row.RowNumber()
            };

            for (int c = 1; c <= colCount; c++)
            {
                string header = table.Headers[c - 1];
                var cell = row.Cell(c);

                // Если в Excel ячейка имеет тип Дата, берем чистую дату dd.MM.yyyy,
                // чтобы не зависеть от кривого форматирования внутри файла
                string value = cell.DataType == XLDataType.DateTime
                    ? cell.GetDateTime().ToString("dd.MM.yyyy")
                    : cell.GetFormattedString().Trim();

                excelRow.Cells[header] = value;
            }

            table.Rows.Add(excelRow);
        }

        return table;
    }
}
