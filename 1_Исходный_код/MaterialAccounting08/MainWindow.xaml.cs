using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MaterialAccounting08.Data;
using MaterialAccounting08.Models;
using MaterialAccounting08.Views;

namespace MaterialAccounting08;

public partial class MainWindow : Window
{
    private readonly MaterialRepository _materials = new();
    private readonly SupplierRepository _suppliers = new();

    private List<Material> _materialList = new();
    private List<Supplier> _supplierList = new();
    private List<Material> _filteredMaterials = new();

    private const int PageSize = 15;
    private int _currentPage = 1;

    public MainWindow() => InitializeComponent();

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        await RefreshAllAsync();
    }

    private async Task RefreshAllAsync()
    {
        try
        {
            StatusText.Text = "Загрузка данных...";
            _materialList = await _materials.GetMaterialsAsync();

            var types = await _materials.GetMaterialTypesAsync();
            var selected = TypeFilter.SelectedItem?.ToString() ?? "Все типы";

            TypeFilter.SelectionChanged -= TypeFilter_SelectionChanged;
            TypeFilter.ItemsSource = new[] { "Все типы" }.Concat(types.Select(t => t.Title)).ToList();
            TypeFilter.SelectedItem = TypeFilter.Items.Contains(selected) ? selected : "Все типы";
            TypeFilter.SelectionChanged += TypeFilter_SelectionChanged;

            _supplierList = await _suppliers.GetAllAsync();
            SupplierGrid.ItemsSource = _supplierList;

            _currentPage = 1;
            ApplyFilters();
            StatusText.Text = $"Материалов в базе: {_materialList.Count} • Поставщиков: {_supplierList.Count}";
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private void ApplyFilters()
    {
        // События WPF могут сработать во время InitializeComponent,
        // когда элементы интерфейса ещё не созданы полностью.
        if (!IsLoaded || SearchBox == null || TypeFilter == null ||
            LowStockCheck == null || SortFilter == null ||
            MaterialGrid == null || PageInfoText == null ||
            PreviousPageButton == null || NextPageButton == null ||
            PageNumbersPanel == null || ResultCountText == null)
        {
            return;
        }

        string query = SearchBox.Text.Trim();
        string selectedType = TypeFilter.SelectedItem?.ToString() ?? "Все типы";

        IEnumerable<Material> result = _materialList;

        if (!string.IsNullOrWhiteSpace(query))
        {
            result = result.Where(m =>
                (m.Title?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (m.Description?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        if (selectedType != "Все типы")
            result = result.Where(m => m.MaterialType == selectedType);

        if (LowStockCheck.IsChecked == true)
            result = result.Where(m => m.CountInStock < m.MinCount);

        string sort = (SortFilter.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "none";

        result = sort switch
        {
            "title_asc" => result.OrderBy(m => m.Title),
            "title_desc" => result.OrderByDescending(m => m.Title),
            "stock_asc" => result.OrderBy(m => m.CountInStock),
            "stock_desc" => result.OrderByDescending(m => m.CountInStock),
            "cost_asc" => result.OrderBy(m => m.Cost),
            "cost_desc" => result.OrderByDescending(m => m.Cost),
            _ => result.OrderBy(m => m.ID)
        };

        _filteredMaterials = result.ToList();

        int totalPages = Math.Max(1, (int)Math.Ceiling(_filteredMaterials.Count / (double)PageSize));
        if (_currentPage > totalPages)
            _currentPage = totalPages;

        var pageItems = _filteredMaterials
            .Skip((_currentPage - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        MaterialGrid.ItemsSource = pageItems;

        int first = _filteredMaterials.Count == 0 ? 0 : (_currentPage - 1) * PageSize + 1;
        int last = Math.Min(_currentPage * PageSize, _filteredMaterials.Count);

        ResultCountText.Text = $"Показано: {_filteredMaterials.Count} из {_materialList.Count}";
        PageInfoText.Text = _filteredMaterials.Count == 0
            ? "Нет материалов для отображения"
            : $"Записи {first}–{last} из {_filteredMaterials.Count}";

        PreviousPageButton.IsEnabled = _currentPage > 1;
        NextPageButton.IsEnabled = _currentPage < totalPages;

        BuildPageButtons(totalPages);
    }

    private void BuildPageButtons(int totalPages)
    {
        PageNumbersPanel.Children.Clear();

        for (int page = 1; page <= totalPages; page++)
        {
            int pageNumber = page;
            var button = new Button
            {
                Content = pageNumber.ToString(),
                Padding = new Thickness(9, 4, 9, 4),
                Margin = new Thickness(2, 0, 2, 0),
                MinWidth = 30,
                FontWeight = pageNumber == _currentPage ? FontWeights.Bold : FontWeights.Normal,
                Background = pageNumber == _currentPage
                    ? System.Windows.Media.Brushes.LightSteelBlue
                    : System.Windows.Media.Brushes.White,
                Tag = pageNumber
            };

            button.Click += (_, _) =>
            {
                _currentPage = pageNumber;
                ApplyFilters();
            };

            PageNumbersPanel.Children.Add(button);
        }
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _currentPage = 1;
        ApplyFilters();
    }

    private void TypeFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _currentPage = 1;
        ApplyFilters();
    }

    private void SortFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _currentPage = 1;
        ApplyFilters();
    }

    private void LowStock_Changed(object sender, RoutedEventArgs e)
    {
        _currentPage = 1;
        ApplyFilters();
    }

    private void PreviousPage_Click(object sender, RoutedEventArgs e)
    {
        if (_currentPage > 1)
        {
            _currentPage--;
            ApplyFilters();
        }
    }

    private void NextPage_Click(object sender, RoutedEventArgs e)
    {
        int totalPages = Math.Max(1, (int)Math.Ceiling(_filteredMaterials.Count / (double)PageSize));
        if (_currentPage < totalPages)
        {
            _currentPage++;
            ApplyFilters();
        }
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RefreshAllAsync();
    private async void RefreshSuppliers_Click(object sender, RoutedEventArgs e) => await RefreshAllAsync();
    private async void RefreshHistory_Click(object sender, RoutedEventArgs e) => await LoadHistoryAsync();

    private async Task LoadHistoryAsync()
    {
        try
        {
            HistoryGrid.ItemsSource = await _materials.GetHistoryAsync();
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private async Task<List<(int Id, string Title)>> GetTypesAsync() =>
        await _materials.GetMaterialTypesAsync();

    private async void AddMaterial_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dlg = new MaterialEditWindow(null, await GetTypesAsync()) { Owner = this };
            if (dlg.ShowDialog() == true)
            {
                await _materials.SaveMaterialAsync(dlg.Result);
                await RefreshAllAsync();
            }
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private async void EditMaterial_Click(object sender, RoutedEventArgs e)
    {
        if (MaterialGrid.SelectedItem is not Material selected)
        {
            SelectPrompt();
            return;
        }

        try
        {
            var dlg = new MaterialEditWindow(selected, await GetTypesAsync()) { Owner = this };
            if (dlg.ShowDialog() == true)
            {
                await _materials.SaveMaterialAsync(dlg.Result);
                await RefreshAllAsync();
            }
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private async void MaterialGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (MaterialGrid.SelectedItem is Material)
            await EditSelectedMaterialAsync();
    }

    private async Task EditSelectedMaterialAsync()
    {
        if (MaterialGrid.SelectedItem is not Material selected)
            return;

        try
        {
            var dlg = new MaterialEditWindow(selected, await GetTypesAsync()) { Owner = this };
            if (dlg.ShowDialog() == true)
            {
                await _materials.SaveMaterialAsync(dlg.Result);
                await RefreshAllAsync();
            }
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private async void DeleteMaterial_Click(object sender, RoutedEventArgs e)
    {
        if (MaterialGrid.SelectedItem is not Material selected)
        {
            SelectPrompt();
            return;
        }

        if (MessageBox.Show($"Удалить материал «{selected.Title}»?", "Подтверждение",
            MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        try
        {
            await _materials.DeleteMaterialAsync(selected.ID);
            await RefreshAllAsync();
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private async void AddSupplier_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SupplierEditWindow(null) { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            try
            {
                await _suppliers.SaveAsync(dlg.Result);
                await RefreshAllAsync();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }
    }

    private async void EditSupplier_Click(object sender, RoutedEventArgs e)
    {
        if (SupplierGrid.SelectedItem is not Supplier selected)
        {
            SelectPrompt();
            return;
        }

        var dlg = new SupplierEditWindow(selected) { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            try
            {
                await _suppliers.SaveAsync(dlg.Result);
                await RefreshAllAsync();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }
    }

    private async void DeleteSupplier_Click(object sender, RoutedEventArgs e)
    {
        if (SupplierGrid.SelectedItem is not Supplier selected)
        {
            SelectPrompt();
            return;
        }

        if (MessageBox.Show($"Удалить поставщика «{selected.Title}»?", "Подтверждение",
            MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        try
        {
            await _suppliers.DeleteAsync(selected.ID);
            await RefreshAllAsync();
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private async Task RunStockOperationAsync(bool receipt, bool inventory)
    {
        var dlg = new StockOperationWindow(_materialList, inventory ? "Инвентаризация" :
            receipt ? "Поступление материалов" : "Расход / отпуск в производство")
        { Owner = this };

        if (dlg.ShowDialog() != true)
            return;

        try
        {
            if (inventory)
            {
                await _materials.SetStockAsync(dlg.SelectedMaterial.ID, dlg.Amount);
            }
            else
            {
                if (dlg.Amount <= 0)
                    throw new InvalidOperationException("Для поступления и расхода количество должно быть больше нуля.");

                await _materials.ChangeStockAsync(dlg.SelectedMaterial.ID, dlg.Amount, receipt);
            }

            await RefreshAllAsync();
            await LoadHistoryAsync();
            StatusText.Text = "Операция выполнена, история остатков обновлена.";
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private async void Receipt_Click(object sender, RoutedEventArgs e) => await RunStockOperationAsync(true, false);
    private async void Issue_Click(object sender, RoutedEventArgs e) => await RunStockOperationAsync(false, false);
    private async void Inventory_Click(object sender, RoutedEventArgs e) => await RunStockOperationAsync(false, true);

    private void SelectPrompt() =>
        MessageBox.Show("Сначала выберите запись.", "Внимание",
            MessageBoxButton.OK, MessageBoxImage.Information);

    private void ShowError(Exception ex) =>
        MessageBox.Show(ex.Message, "Ошибка",
            MessageBoxButton.OK, MessageBoxImage.Error);
}
