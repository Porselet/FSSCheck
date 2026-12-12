namespace MashaExcel;

public class ExcelRow
{
    public int RowNumber { get; set; }
    public Dictionary<string, string> Cells { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    // Удобный доступ к ячейке по имени столбца: row["Артикул"]
    public string this[string columnName] =>
        Cells.TryGetValue(columnName, out var val) ? val : string.Empty;
}

public class ExcelTable
{
    public string FileName { get; set; } = string.Empty;
    public List<string> Headers { get; set; } = new();
    public List<ExcelRow> Rows { get; set; } = new();
}
