using System.Globalization;
using System.Windows;
using MaterialAccounting08.Models;

namespace MaterialAccounting08.Views;

public partial class StockOperationWindow : Window
{
    public Material SelectedMaterial => (Material)MaterialBox.SelectedItem;
    public double Amount { get; private set; }

    public StockOperationWindow(List<Material> materials, string title)
    {
        InitializeComponent();
        HeaderText.Text=title;
        MaterialBox.ItemsSource=materials;
        if (materials.Count>0) MaterialBox.SelectedIndex=0;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (MaterialBox.SelectedItem is null ||
            !double.TryParse(AmountBox.Text.Replace(',', '.'), NumberStyles.Any,
                CultureInfo.InvariantCulture, out var amount) || amount<0)
        { MessageBox.Show("Выберите материал и введите количество не меньше нуля."); return; }
        Amount=amount;
        DialogResult=true;
    }
}