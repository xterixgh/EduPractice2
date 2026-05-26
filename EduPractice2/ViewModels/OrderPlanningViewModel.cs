using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EduPractice2.Models;
using EduPractice2.Services;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace EduPractice2.ViewModels;

public partial class OrderPlanningViewModel : ViewModelBase
{
    private readonly OrderItem _order;
    private readonly Action _back;

    [ObservableProperty] private string _title = "";
    [ObservableProperty] private ObservableCollection<string> _needLines = new();
    [ObservableProperty] private string _summaryText = "";
    [ObservableProperty] private string _reportText = "";
    [ObservableProperty] private ObservableCollection<ProductionScheduler.ScheduleItem> _schedule = new();

    public ICommand BackCommand { get; }
    public ICommand PrintCommand { get; }

    public OrderPlanningViewModel(User user, Role role, DatabaseService db, OrderItem order, Action back, Action<string, string> openPrint)
        : base(user, role, db)
    {
        _order = order;
        _back = back;
        BackCommand = new RelayCommand(_back);
        PrintCommand = new RelayCommand(() => openPrint(Title, ReportText));
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        var order = _order;
        Title = $"Расчёт заказа: {order.OrderNumber}";
        var needs = await SpecNeedHelper.BuildNeedRowsAsync(DbService, order.IdProduct, order.OrderQuantity);
        NeedLines.Clear();
        foreach (var row in needs)
            NeedLines.Add($"{row.ItemType} | {row.Article} | {row.Name} | нужно: {row.RequiredQty} | склад: {row.StockQty} | не хватает: {row.MissingQty}");

        var schedule = await ProductionScheduler.BuildAsync(DbService, order.IdProduct, order.OrderQuantity);
        Schedule.Clear();
        foreach (var s in schedule) Schedule.Add(s);
        OnPropertyChanged(nameof(Schedule));

        var totalCost = needs.Sum(r => r.TotalCost);
        var deliveryDays = needs.Where(r => r.MissingQty > 0).Select(r => r.DeliveryDays).DefaultIfEmpty(0).Max();
        var productionMinutes = schedule.Count > 0 ? schedule.Max(s => s.EndMin) : 0;
        var productionDays = (productionMinutes + 479) / 480;

        SummaryText = $"Себестоимость: {totalCost} | Доставка: {deliveryDays} дн. | Производство: ~{productionDays} раб. дн.";

        var sb = new StringBuilder();
        sb.AppendLine(Title);
        sb.AppendLine();
        foreach (var line in NeedLines) sb.AppendLine(line);
        sb.AppendLine();
        sb.AppendLine(SummaryText);
        sb.AppendLine();
        sb.AppendLine("--- Диаграмма Ганта (операции) ---");
        foreach (var s in schedule)
            sb.AppendLine($"{s.EquipmentMarking} | {s.OperationName} | {s.StartMin}-{s.EndMin} мин");
        ReportText = sb.ToString();
    }
}
