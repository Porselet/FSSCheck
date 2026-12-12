using FSSCheck;
using Microsoft.Win32;
using System.Data;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace MashaExcel;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private readonly SearchService _searchService = new();
    private readonly TableBuilderService _tableBuilder = new();
    private readonly ExcelExportService _exportService = new();

    private ExcelTable? _table;
    private List<NumberNode> _allNodes = new();
    private DataTable? _currentViewTable;

    public MainWindow()
    {
        InitializeComponent();
        _settings = AppSettings.Load();
        UpdateBadges();

        Loaded += async (_, _) =>
        {
            if (!string.IsNullOrEmpty(_settings.LastExcelPath) && File.Exists(_settings.LastExcelPath))
            {
                await LoadExcelFileAsync(_settings.LastExcelPath, silent: true);
            }
            else if (_settings.SavedNumbers.Count > 0)
            {
                RebuildNumberNodes();
            }
        };
    }

    private async void BtnLoadExcel_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Excel файлы (*.xlsx;*.xlsm)|*.xlsx;*.xlsm",
            Title = "Выберите файл выгрузки Excel"
        };

        if (dialog.ShowDialog() == true)
            await LoadExcelFileAsync(dialog.FileName, silent: false);
    }

    private async Task LoadExcelFileAsync(string path, bool silent)
    {
        SetLoadingState(true, $"Загрузка файла: {Path.GetFileName(path)}...");

        try
        {
            var loadedTable = await Task.Run(() => ExcelLoader.Load(path));

            _table = loadedTable;
            _settings.LastExcelPath = path;

            if (string.IsNullOrEmpty(_settings.KeyColumn) && _table.Headers.Count > 0)
                _settings.KeyColumn = _table.Headers[0];

            _settings.Save();
            TxtFileInfo.Text = $"Файл: {_table.FileName} ({_table.Rows.Count} стр.)";
            RebuildNumberNodes();
        }
        catch (Exception ex)
        {
            TxtStatus.Text = "Ошибка загрузки файла.";
            if (!silent)
                MessageBox.Show($"Ошибка чтения файла:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            SetLoadingState(false);
        }
    }

    private void SetLoadingState(bool isLoading, string? statusMessage = null)
    {
        TopToolbar.IsEnabled = !isLoading;
        LstNumbers.IsEnabled = !isLoading;
        LoadProgress.Visibility = isLoading ? Visibility.Visible : Visibility.Collapsed;
        Cursor = isLoading ? System.Windows.Input.Cursors.Wait : null;

        if (!string.IsNullOrEmpty(statusMessage))
            TxtStatus.Text = statusMessage;
    }

    private void BtnEditNumbers_Click(object sender, RoutedEventArgs e)
    {
        var editor = new NumbersEditorWindow(_settings.SavedNumbers) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            _settings.SavedNumbers = editor.ResultNumbers;
            _settings.Save();
            RebuildNumberNodes();
        }
    }

    private void BtnSettings_Click(object sender, RoutedEventArgs e)
    {
        var win = new SettingsWindow(_settings, _table?.Headers) { Owner = this };
        if (win.ShowDialog() == true)
        {
            UpdateBadges();
            RebuildNumberNodes();
        }
    }

    private void UpdateBadges()
    {
        string baseText = _settings.Filters.Count == 0
            ? "Фильтры выкл."
            : $"Фильтров: {_settings.Filters.Count} ({(_settings.IsAndLogic ? "И" : "ИЛИ")})";

        if (_settings.RemoveDuplicates && !string.IsNullOrEmpty(_settings.DeduplicateColumn))
            baseText += $" | Уник: [{_settings.DeduplicateColumn}]";

        TxtActiveFiltersBadge.Text = baseText;
    }


    private void RebuildNumberNodes()
    {
        string? previousSelected = (LstNumbers.SelectedItem as NumberNode)?.Number;

        if (_settings.SavedNumbers.Count == 0)
        {
            _allNodes.Clear();
            LstNumbers.ItemsSource = null;
            SetCurrentTable(null);
            return;
        }

        _allNodes = _searchService.BuildNodes(_table, _settings);
        FilterNodesList(previousSelected);

        int foundNumbers = _allNodes.Count(n => n.HasMatches);
        TxtStatus.Text = $"Номеров в списке: {_allNodes.Count} | Найдено с учётом фильтров: {foundNumbers} | Столбец поиска: [{_settings.KeyColumn}]";
    }

    private void TxtSearchNumber_TextChanged(object sender, TextChangedEventArgs e) =>
        FilterNodesList((LstNumbers.SelectedItem as NumberNode)?.Number);

    private void FilterNodesList(string? restoreNumber = null)
    {
        string query = TxtSearchNumber.Text.Trim();
        var visible = string.IsNullOrEmpty(query)
            ? _allNodes
            : _allNodes.Where(n => n.Number.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();

        LstNumbers.ItemsSource = visible;

        if (visible.Count == 0)
        {
            SetCurrentTable(null);
            return;
        }

        var toSelect = restoreNumber != null
            ? visible.FirstOrDefault(n => string.Equals(n.Number, restoreNumber, StringComparison.OrdinalIgnoreCase))
            : null;

        LstNumbers.SelectedItem = toSelect ?? visible[0];
    }

    private void LstNumbers_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LstNumbers.SelectedItem is not NumberNode node || _table == null)
        {
            SetCurrentTable(null);
            return;
        }

        var matched = _searchService.FindRowsByNumber(_table, node.Number, _settings);
        var filtered = _searchService.ApplyGlobalFilters(matched, _settings);

        SetCurrentTable(_tableBuilder.BuildTypedDataTable(_table.Headers, filtered));
        TxtStatus.Text = $"Номер: {node.Number} — показано {filtered.Count} из {matched.Count} строк (столбец [{_settings.KeyColumn}]).";
    }

    private void SetCurrentTable(DataTable? dt)
    {
        _currentViewTable = dt;
        GridDetails.ItemsSource = dt?.DefaultView;
        BtnExport.IsEnabled = dt != null && dt.Rows.Count > 0;
    }

    private void GridDetails_AutoGeneratingColumn(object? sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        if (e.PropertyType == typeof(DateTime) && e.Column is DataGridTextColumn textCol)
        {
            textCol.Binding.StringFormat = "dd.MM.yyyy";
        }
    }

    private void BtnExport_Click(object sender, RoutedEventArgs e)
    {
        if (_currentViewTable == null || _currentViewTable.Rows.Count == 0 || LstNumbers.SelectedItem is not NumberNode node)
            return;

        var dialog = new SaveFileDialog
        {
            Filter = "Excel файл (*.xlsx)|*.xlsx",
            FileName = _exportService.BuildDefaultFileName(node.Number, _settings),
            DefaultExt = ".xlsx",
            Title = "Сохранить таблицу в Excel"
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            _exportService.ExportDataTable(_currentViewTable, dialog.FileName);
            TxtStatus.Text = $"Файл сохранён: {dialog.FileName}";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка при сохранении Excel:\n{ex.Message}", "Ошибка экспорта", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }


    private void BtnHelp_Click(object sender, RoutedEventArgs e)
    {
        var help = new HelpWindow { Owner = this };
        help.ShowDialog();
    }

}
