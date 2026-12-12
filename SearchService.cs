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
        IEnumerable<ExcelRow> result = rows;

        // 1. Фильтрация по правилам
        if (settings.Filters.Count > 0)
        {
            result = result.Where(row => settings.IsAndLogic
                ? settings.Filters.All(f => f.IsMatch(row))
                : settings.Filters.Any(f => f.IsMatch(row)));
        }

        var list = result.ToList();

        // 2. Удаление дубликатов по выбранному столбцу
        if (settings.RemoveDuplicates && !string.IsNullOrEmpty(settings.DeduplicateColumn))
        {
            list = Deduplicate(list, settings.DeduplicateColumn, settings.KeepFirstDuplicate);
        }

        return list;
    }

    private static List<ExcelRow> Deduplicate(List<ExcelRow> rows, string column, bool keepFirst)
    {
        if (keepFirst)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var unique = new List<ExcelRow>(rows.Count);

            foreach (var row in rows)
            {
                string key = row[column].Trim();
                if (seen.Add(key))
                    unique.Add(row);
            }

            return unique;
        }
        else
        {
            // Проходим с конца, чтобы оставить последние вхождения, затем восстанавливаем исходный порядок
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var uniqueReversed = new List<ExcelRow>(rows.Count);

            for (int i = rows.Count - 1; i >= 0; i--)
            {
                string key = rows[i][column].Trim();
                if (seen.Add(key))
                    uniqueReversed.Add(rows[i]);
            }

            uniqueReversed.Reverse();
            return uniqueReversed;
        }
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
