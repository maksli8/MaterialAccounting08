using System.IO;
using System.Windows.Media.Imaging;

namespace MaterialAccounting08.Models;

public class Material
{
    public int ID { get; set; }
    public string Title { get; set; } = "";
    public string MaterialType { get; set; } = "";
    public int MaterialTypeID { get; set; }
    public double CountInStock { get; set; }
    public double MinCount { get; set; }
    public int CountInPack { get; set; }
    public string Unit { get; set; } = "";
    public decimal Cost { get; set; }
    public string? Image { get; set; }
    public string? Description { get; set; }
    public string Suppliers { get; set; } = "";

    public string StockStatus =>
        CountInStock < MinCount ? "Ниже минимума" :
        StockLevel == "Near" ? "Близко к минимуму" : "В норме";

    // Near — остаток не более чем на 20% выше минимального.
    // Low — остаток ниже минимального.
    // Normal — запас достаточный.
    public string StockLevel =>
        CountInStock < MinCount ? "Low" :
        MinCount > 0 && CountInStock <= MinCount * 1.2 ? "Near" : "Normal";

    public BitmapImage? ImageSource
    {
        get
        {
            string file = string.IsNullOrWhiteSpace(Image)
                ? "picture.png"
                : Path.GetFileName(Image);

            string path = Path.Combine(
                AppContext.BaseDirectory,
                "materials",
                file
            );

            if (!File.Exists(path))
            {
                path = Path.Combine(
                    AppContext.BaseDirectory,
                    "materials",
                    "picture.png"
                );
            }

            if (!File.Exists(path))
                return null;

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(path);
            bitmap.EndInit();
            bitmap.Freeze();

            return bitmap;
        }
    }
}
