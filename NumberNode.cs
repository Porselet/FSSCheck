namespace MashaExcel;

public class NumberNode
{
    public string Number { get; set; } = string.Empty;
    public int FilteredCount { get; set; }
    public int TotalCount { get; set; }

    public bool HasMatches => FilteredCount > 0;

    public string BadgeText => FilteredCount == TotalCount
        ? $"{FilteredCount}"
        : $"{FilteredCount} / {TotalCount}";
}
