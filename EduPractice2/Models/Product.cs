namespace EduPractice2.Models;

public class Product
{
    public int IdProduct { get; set; }
    public string ProductName { get; set; } = "";
    public string DimensionsText { get; set; } = "";
    public override string ToString() => ProductName;
}
