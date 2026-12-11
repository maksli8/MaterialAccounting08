using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using MaterialAccounting08.Models;

namespace MaterialAccounting08.Views;

public partial class SupplierEditWindow : Window
{
    public Supplier Result { get; private set; }

    public SupplierEditWindow(Supplier? supplier)
    {
        InitializeComponent();
        Result = supplier is null ? new Supplier() : new Supplier {
            ID=supplier.ID, Title=supplier.Title, INN=supplier.INN,
            StartDate=supplier.StartDate, QualityRating=supplier.QualityRating,
            SupplierType=supplier.SupplierType
        };
        TitleBox.Text=Result.Title; InnBox.Text=Result.INN;
        RatingBox.Text=Result.QualityRating?.ToString() ?? "";
        DateBox.Text=Result.StartDate?.ToString("dd.MM.yyyy") ?? "";
        foreach (ComboBoxItem item in TypeBox.Items)
            if (item.Content?.ToString()==Result.SupplierType) TypeBox.SelectedItem=item;
        if (TypeBox.SelectedIndex<0) TypeBox.SelectedIndex=0;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(RatingBox.Text) &&
            (!int.TryParse(RatingBox.Text, out int rating) || rating<0 || rating>10))
        { MessageBox.Show("Рейтинг должен быть от 0 до 10."); return; }

        DateTime? date=null;
        if (!string.IsNullOrWhiteSpace(DateBox.Text))
        {
            if (!DateTime.TryParseExact(DateBox.Text, "dd.MM.yyyy", CultureInfo.GetCultureInfo("ru-RU"),
                DateTimeStyles.None, out var parsed))
            { MessageBox.Show("Введите дату в формате дд.мм.гггг."); return; }
            date=parsed;
        }
        Result.Title=TitleBox.Text.Trim();
        Result.INN=InnBox.Text.Trim();
        Result.SupplierType=(TypeBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";
        Result.QualityRating=string.IsNullOrWhiteSpace(RatingBox.Text) ? null : int.Parse(RatingBox.Text);
        Result.StartDate=date;
        DialogResult=true;
    }
}