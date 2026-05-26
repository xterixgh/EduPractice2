namespace EduPractice2.Models;

public class WorkshopItem
{
    public int IdWorkshop { get; set; }
    public string WorkshopName { get; set; } = "";
    public override string ToString() => WorkshopName;
}
