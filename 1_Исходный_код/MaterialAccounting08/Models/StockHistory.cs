namespace MaterialAccounting08.Models;

public class StockHistory
{
    public int ID { get; set; }
    public int MaterialID { get; set; }
    public string MaterialTitle { get; set; } = "";
    public DateTime ChangeDate { get; set; }
    public double CountValue { get; set; }
    public string Operation { get; set; } = "Изменение остатка";
}