using System.Globalization;

namespace MashaExcel;

public class FilterRule
{
    public string Column { get; set; } = string.Empty;
    public string Operator { get; set; } = "=";
    public string Value { get; set; } = string.Empty;

    public string DisplayText => $"[{Column}] {Operator} \"{(string.IsNullOrEmpty(Value) ? "пусто" : Value)}\"";

    public bool IsMatch(ExcelRow row)
    {
        string cellValue = row[Column];

        if (Operator is "=" or "!=")
        {
            bool isEqual = string.Equals(cellValue, Value, StringComparison.OrdinalIgnoreCase);
            return Operator == "=" ? isEqual : !isEqual;
        }

        if (Operator is "содержит" or "не содержит")
        {
            bool contains = cellValue.Contains(Value, StringComparison.OrdinalIgnoreCase);
            return Operator == "содержит" ? contains : !contains;
        }

        if (Operator is ">" or "<" or ">=" or "<=")
        {
            // 1. Пробуем сравнить как даты
            if (DateParser.TryParseDate(Value, out var targetDate))
            {
                if (!DateParser.TryParseDate(cellValue, out var cellDate))
                    return false;

                return Operator switch
                {
                    ">" => cellDate > targetDate,
                    "<" => cellDate < targetDate,
                    ">=" => cellDate >= targetDate,
                    "<=" => cellDate <= targetDate,
                    _ => true
                };
            }

            // 2. Пробуем сравнить как числа
            if (TryParseNumber(Value, out var targetNum) && TryParseNumber(cellValue, out var cellNum))
            {
                return Operator switch
                {
                    ">" => cellNum > targetNum,
                    "<" => cellNum < targetNum,
                    ">=" => cellNum >= targetNum,
                    "<=" => cellNum <= targetNum,
                    _ => true
                };
            }

            return false;
        }

        return true;
    }

    private static bool TryParseNumber(string input, out decimal number)
    {
        string normalized = input.Trim().Replace(" ", "").Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out number);
    }
}
