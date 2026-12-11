
using System.Globalization;
using System.Windows;
using MaterialAccounting08.Models;

namespace MaterialAccounting08.Views;

public partial class MaterialEditWindow : Window
{
    private readonly List<MaterialTypeOption> _types;

    public Material Result { get; private set; }

    // Отдельный класс для корректной привязки ComboBox в WPF
    private class MaterialTypeOption
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
    }

    public MaterialEditWindow(
        Material? material,
        List<(int Id, string Title)> types)
    {
        InitializeComponent();

        _types = types
            .Select(t => new MaterialTypeOption
            {
                Id = t.Id,
                Title = t.Title
            })
            .ToList();

        TypeBox.ItemsSource = _types;
        TypeBox.DisplayMemberPath = nameof(MaterialTypeOption.Title);
        TypeBox.SelectedValuePath = nameof(MaterialTypeOption.Id);

        Result = material is null
            ? new Material()
            : new Material
            {
                ID = material.ID,
                Title = material.Title,
                MaterialTypeID = material.MaterialTypeID,
                MaterialType = material.MaterialType,
                CountInStock = material.CountInStock,
                MinCount = material.MinCount,
                CountInPack = material.CountInPack,
                Unit = material.Unit,
                Cost = material.Cost,
                Image = material.Image,
                Description = material.Description
            };

        TitleBox.Text = Result.Title;

        StockBox.Text = Result.CountInStock.ToString(
            CultureInfo.InvariantCulture);

        MinBox.Text = Result.MinCount.ToString(
            CultureInfo.InvariantCulture);

        PackBox.Text = Result.CountInPack.ToString();

        UnitBox.Text = Result.Unit;

        CostBox.Text = Result.Cost.ToString(
            CultureInfo.InvariantCulture);

        ImageBox.Text = Result.Image ?? "";
        DescriptionBox.Text = Result.Description ?? "";

        // Для существующего материала выбираем его текущий тип
        TypeBox.SelectedValue = Result.MaterialTypeID;

        // Если тип не найден, выбираем первый доступный
        if (TypeBox.SelectedIndex < 0 && _types.Count > 0)
            TypeBox.SelectedIndex = 0;

        // Остаток существующего материала меняется через складские операции
        StockBox.IsReadOnly = Result.ID != 0;

        if (Result.ID != 0)
        {
            StockBox.ToolTip =
                "Для изменения остатка используйте складские операции.";
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TitleBox.Text))
        {
            MessageBox.Show(
                "Введите название материала.",
                "Проверка данных",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        bool stockValid = double.TryParse(
            StockBox.Text.Replace(',', '.'),
            NumberStyles.Any,
            CultureInfo.InvariantCulture,
            out var stock);

        bool minValid = double.TryParse(
            MinBox.Text.Replace(',', '.'),
            NumberStyles.Any,
            CultureInfo.InvariantCulture,
            out var min);

        bool packValid = int.TryParse(
            PackBox.Text,
            out var pack);

        bool costValid = decimal.TryParse(
            CostBox.Text.Replace(',', '.'),
            NumberStyles.Any,
            CultureInfo.InvariantCulture,
            out var cost);

        if (!stockValid || !minValid || !packValid || !costValid ||
            TypeBox.SelectedValue is not int typeId)
        {
            MessageBox.Show(
                "Проверьте числовые поля и выберите тип материала.",
                "Проверка данных",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        if (stock < 0 || min < 0 || pack < 0 || cost < 0)
        {
            MessageBox.Show(
                "Количество, минимальный остаток и цена не могут быть отрицательными.",
                "Проверка данных",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        Result.Title = TitleBox.Text.Trim();
        Result.MaterialTypeID = typeId;

        // При редактировании остаток не меняем через карточку
        if (Result.ID == 0)
            Result.CountInStock = stock;

        Result.MinCount = min;
        Result.CountInPack = pack;
        Result.Unit = UnitBox.Text.Trim();
        Result.Cost = cost;

        Result.Image = string.IsNullOrWhiteSpace(ImageBox.Text)
            ? null
            : ImageBox.Text.Trim();

        Result.Description = string.IsNullOrWhiteSpace(DescriptionBox.Text)
            ? null
            : DescriptionBox.Text.Trim();

        DialogResult = true;
    }
}
