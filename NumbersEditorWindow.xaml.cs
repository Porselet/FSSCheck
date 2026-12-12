using System.Windows;
using System.Windows.Controls;

namespace MashaExcel;

public partial class NumbersEditorWindow : Window
{
    public List<string> ResultNumbers { get; private set; } = new();

    public NumbersEditorWindow(IEnumerable<string> currentNumbers)
    {
        InitializeComponent();
        TxtNumbers.Text = string.Join(Environment.NewLine, currentNumbers);
        TxtNumbers.Focus();
        TxtNumbers.CaretIndex = TxtNumbers.Text.Length;
    }

    private List<string> ParseLines()
    {
        return TxtNumbers.Text
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim())
            .Where(line => !string.IsNullOrEmpty(line))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private void TxtNumbers_TextChanged(object sender, TextChangedEventArgs e)
    {
        TxtCount.Text = $"Уникальных номеров: {ParseLines().Count}";
    }

    private void BtnPaste_Click(object sender, RoutedEventArgs e)
    {
        if (!Clipboard.ContainsText()) return;

        string clip = Clipboard.GetText().Trim();
        if (string.IsNullOrEmpty(TxtNumbers.Text))
            TxtNumbers.Text = clip;
        else
            TxtNumbers.Text = TxtNumbers.Text.TrimEnd() + Environment.NewLine + clip;
    }

    private void BtnClear_Click(object sender, RoutedEventArgs e) => TxtNumbers.Clear();

    private void BtnApply_Click(object sender, RoutedEventArgs e)
    {
        ResultNumbers = ParseLines();
        DialogResult = true;
    }
}
