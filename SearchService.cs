namespace MashaExcel;

public class SearchService
{
    public List<ExcelRow> FindRowsByNumber(ExcelTable? table, string number, AppSettings settings)
    {
        if (table == null || string.IsNullOrEmpty(settings.KeyColumn))
            return new List<ExcelRow>();

        return table.Rows
            .Where(row =>
            {
                string cell = row[settings.KeyColumn];
                if (string.IsNullOrEmpty(cell))
                    return false;

                return settings.ExactNumberMatch
                    ? string.Equals(cell, number, StringComparison.OrdinalIgnoreCase)
                    : cell.Contains(number, StringComparison.OrdinalIgnoreCase);
            })
            .ToList();
    }

    public List<ExcelRow> ApplyGlobalFilters(List<ExcelRow> rows, AppSettings settings)
    {
        if (settings.Filters.Count == 0)
            return rows;

        return rows
            .Where(row => settings.IsAndLogic
                ? settings.Filters.All(f => f.IsMatch(row))
                : settings.Filters.Any(f => f.IsMatch(row)))
            .ToList();
    }

    public List<NumberNode> BuildNodes(ExcelTable? table, AppSettings settings)
    {
        var nodes = new List<NumberNode>();

        foreach (var num in settings.SavedNumbers)
        {
            var matched = FindRowsByNumber(table, num, settings);
            var filtered = ApplyGlobalFilters(matched, settings);

            nodes.Add(new NumberNode
            {
                Number = num,
                TotalCount = matched.Count,
                FilteredCount = filtered.Count
            });
        }

        return nodes;
    }
}
