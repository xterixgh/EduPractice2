using System;

namespace EduPractice2.Models;

public class OrderItem
{
    public int IdOrder { get; set; }
    public string OrderNumber { get; set; } = "";
    public DateOnly OrderDate { get; set; }
    public string OrderName { get; set; } = "";
    public int IdProduct { get; set; }
    public string ProductName { get; set; } = "";
    public int IdCustomerUser { get; set; }
    public string CustomerName { get; set; } = "";
    public int? IdManagerUser { get; set; }
    public string? ManagerName { get; set; }
    public decimal? OrderCost { get; set; }
    public DateOnly? PlannedFinishDate { get; set; }
    public string Status { get; set; } = "Новый";
    public string? RejectReason { get; set; }
    public string? ProductDescription { get; set; }
    public decimal OrderQuantity { get; set; } = 1;

    public string ListText => $"{OrderNumber} | {OrderDate:dd.MM.yyyy} | {Status} | {OrderName}";
}
