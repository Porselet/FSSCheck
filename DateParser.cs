using System.Globalization;

namespace MashaExcel;

public static class DateParser
{
    private static readonly CultureInfo RuCulture = CultureInfo.GetCultureInfo("ru-RU");

    private static readonly string[] Formats =
    {
        "dd.MM.yyyy",
        "d.M.yyyy",
        "dd.MM.yy",
        "d.M.yy",
        "yyyy-MM-dd",
        "dd/MM/yyyy",
        "d/M/yyyy",
        "dd-MM-yyyy",
        "dd.MM.yyyy HH:mm:ss",
        "dd.MM.yyyy H:mm:ss",
        "dd.MM.yyyy HH:mm",
        "yyyy-MM-dd HH:mm:ss"
    };

    public static bool TryParseDate(string? input, out DateTime result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        string cleaned = input.Trim();

        // 1. Сначала пробуем точные форматы (гарантия, что 01.05.2026 — это 1 мая, а не 5 января)
        if (DateTime.TryParseExact(cleaned, Formats, RuCulture, DateTimeStyles.None, out var parsedExact))
        {
            result = parsedExact.Date;
            return true;
        }

        // 2. Резервный разбор через стандартный парсер русской локали
        if (DateTime.TryParse(cleaned, RuCulture, DateTimeStyles.None, out var parsedGeneral))
        {
            result = parsedGeneral.Date;
            return true;
        }

        return false;
    }
}
