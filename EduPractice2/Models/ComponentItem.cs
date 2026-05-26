namespace EduPractice2.Models;

public class ComponentItem
{
    public int IdComponent { get; set; }
    public string Article { get; set; } = "";
    public string ComponentName { get; set; } = "";
    public string ComponentType { get; set; } = "";
    public string UnitName { get; set; } = "";
    public decimal QuantityInStock { get; set; }
    public decimal PurchasePrice { get; set; }
    public string ListText => $"{Article} | {ComponentName} | остаток: {QuantityInStock} {UnitName}";
}
