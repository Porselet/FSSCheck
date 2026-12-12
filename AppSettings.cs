using System.IO;
using System.Text.Json;

namespace MashaExcel;

public class AppSettings
{
    public string LastExcelPath { get; set; } = string.Empty;
    public string KeyColumn { get; set; } = string.Empty;
    public bool ExactNumberMatch { get; set; } = true;
    public bool IsAndLogic { get; set; } = true;
    public List<FilterRule> Filters { get; set; } = new();
    public List<string> SavedNumbers { get; set; } = new();

    // Настройки дедупликации
    public bool RemoveDuplicates { get; set; } = false;
    public string DeduplicateColumn { get; set; } = string.Empty;
    public bool KeepFirstDuplicate { get; set; } = true;

    private static string FilePath =>
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return new AppSettings();

            string json = File.ReadAllText(FilePath);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save()
    {
        try
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(this, options);
            File.WriteAllText(FilePath, json);
        }
        catch
        {
        }
    }
}
