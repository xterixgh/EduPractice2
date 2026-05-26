namespace EduPractice2.Models;

public class MaterialItem
{
    public int IdMaterial { get; set; }
    public string Article { get; set; } = "";
    public string MaterialName { get; set; } = "";
    public string UnitName { get; set; } = "";
    public decimal QuantityInStock { get; set; }
    public string MaterialType { get; set; } = "";
    public decimal PurchasePrice { get; set; }
    public string ListText => $"{Article} | {MaterialName} | остаток: {QuantityInStock} {UnitName}";
}
