using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MashaExcel;

public partial class SettingsWindow : Window
{
    private readonly AppSettings _settings;
    private readonly ObservableCollection<FilterRule> _workingFilters;

    public SettingsWindow(AppSettings settings, List<string>? availableHeaders)
    {
        InitializeComponent();
        _settings = settings;

        _workingFilters = new ObservableCollection<FilterRule>(
            settings.Filters.Select(f => new FilterRule
            {
                Column = f.Column,
                Operator = f.Operator,
                Value = f.Value
            }));

        LstFilters.ItemsSource = _workingFilters;

        if (availableHeaders is { Count: > 0 })
        {
            CmbKeyColumn.ItemsSource = availableHeaders;
            CmbFilterColumn.ItemsSource = availableHeaders;
            CmbDeduplicateColumn.ItemsSource = availableHeaders;
            CmbFilterColumn.SelectedIndex = 0;
        }

        CmbKeyColumn.Text = _settings.KeyColumn;
        ChkExactMatch.IsChecked = _settings.ExactNumberMatch;
        CmbLogic.SelectedIndex = _settings.IsAndLogic ? 0 : 1;

        ChkRemoveDuplicates.IsChecked = _settings.RemoveDuplicates;
        CmbDeduplicateColumn.Text = _settings.DeduplicateColumn;
        CmbKeepMode.SelectedIndex = _settings.KeepFirstDuplicate ? 0 : 1;
        UpdateDeduplicateControlsState();
    }

    private void ChkRemoveDuplicates_Changed(object sender, RoutedEventArgs e) =>
        UpdateDeduplicateControlsState();

    private void UpdateDeduplicateControlsState()
    {
        bool enabled = ChkRemoveDuplicates.IsChecked == true;
        CmbDeduplicateColumn.IsEnabled = enabled;
        CmbKeepMode.IsEnabled = enabled;
    }

    private void TxtFilterValue_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            AddRule();
    }

    private void BtnAddFilter_Click(object sender, RoutedEventArgs e) => AddRule();

    private void AddRule()
    {
        string column = CmbFilterColumn.Text.Trim();
        if (string.IsNullOrEmpty(column))
        {
            MessageBox.Show("Укажите столбец для фильтрации.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        string op = (CmbOperator.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "=";
        string val = TxtFilterValue.Text.Trim();

        _workingFilters.Add(new FilterRule
        {
            Column = column,
            Operator = op,
            Value = val
        });

        TxtFilterValue.Clear();
    }

    private void BtnRemoveFilter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: FilterRule rule })
            _workingFilters.Remove(rule);
    }

    private void BtnClearFilters_Click(object sender, RoutedEventArgs e) => _workingFilters.Clear();

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        bool removeDupes = ChkRemoveDuplicates.IsChecked == true;
        string dedupCol = CmbDeduplicateColumn.Text.Trim();

        if (removeDupes && string.IsNullOrEmpty(dedupCol))
        {
            MessageBox.Show("Укажите столбец для удаления дубликатов.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _settings.KeyColumn = CmbKeyColumn.Text.Trim();
        _settings.ExactNumberMatch = ChkExactMatch.IsChecked == true;
        _settings.IsAndLogic = CmbLogic.SelectedIndex == 0;
        _settings.Filters = _workingFilters.ToList();

        _settings.RemoveDuplicates = removeDupes;
        _settings.DeduplicateColumn = dedupCol;
        _settings.KeepFirstDuplicate = CmbKeepMode.SelectedIndex == 0;

        _settings.Save();
        DialogResult = true;
    }
}
