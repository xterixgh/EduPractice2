using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EduPractice2.Models;
using EduPractice2.Services;
using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace EduPractice2.ViewModels;

public partial class OrdersViewModel : ViewModelBase
{
    private readonly Action _back;
    private readonly Action? _openCreate;
    private readonly Action<OrderItem>? _openPlanning;

    [ObservableProperty] private ObservableCollection<string> _filters = new(["Все", "Новые", "Текущие", "Выполненные", "Отклоненные"]);
    [ObservableProperty] private string _selectedFilter = "Все";
    [ObservableProperty] private ObservableCollection<OrderItem> _orders = new();
    [ObservableProperty] private OrderItem? _selectedOrder;
    [ObservableProperty] private ObservableCollection<string> _history = new();
    [ObservableProperty] private string? _message;
    [ObservableProperty] private string _rejectReason = "";
    [ObservableProperty] private string _orderCostText = "";
    [ObservableProperty] private string _plannedDateText = "";
    [ObservableProperty] private string _qualityParameter = "";
    [ObservableProperty] private string _qualityGrade = "+";
    [ObservableProperty] private string _qualityComment = "";
    [ObservableProperty] private ObservableCollection<string> _orderDrawings = new();

    public bool CanAdd => CurrentRole.Name is "Заказчик" or "Менеджер";
    public bool ShowHistory => CurrentRole.Name is "Директор" or "Менеджер";
    public bool ShowAccept => CurrentRole.Name == "Менеджер" && SelectedOrder?.Status == "Новый";
    public bool ShowReject => CurrentRole.Name == "Менеджер" && SelectedOrder is { Status: "Новый" or "Подтверждение" };
    public bool ShowToPurchase => CurrentRole.Name == "Менеджер" && SelectedOrder?.Status == "Подтверждение";
    public bool ShowToProduction => CurrentRole.Name == "Менеджер" && SelectedOrder?.Status == "Закупка";
    public bool ShowToClosed => CurrentRole.Name == "Менеджер" && SelectedOrder?.Status == "Готов";
    public bool ShowToConfirm => CurrentRole.Name == "Конструктор" && SelectedOrder?.Status == "Составление спецификации";
    public bool ShowToControl => CurrentRole.Name == "Мастер" && SelectedOrder?.Status == "Производство";
    public bool ShowToReady => CurrentRole.Name == "Мастер" && SelectedOrder?.Status == "Контроль";
    public bool ShowQuality => CurrentRole.Name == "Мастер" && SelectedOrder?.Status == "Контроль";
    public bool ShowCustomerEdit => CurrentRole.Name == "Заказчик" && SelectedOrder != null && CustomerOrderPermissions.CanEdit(SelectedOrder.Status);
    public bool ShowCustomerDelete => CurrentRole.Name == "Заказчик" && SelectedOrder != null && CustomerOrderPermissions.CanDelete(SelectedOrder.Status);
    public bool ShowCustomerCancel => CurrentRole.Name == "Заказчик" && SelectedOrder != null && CustomerOrderPermissions.CanCancel(SelectedOrder.Status);
    public bool ShowPlanOrder => CurrentRole.Name == "Менеджер" && SelectedOrder != null &&
        SelectedOrder.IdManagerUser == CurrentUser.IdUser &&
        SelectedOrder.Status is not "Новый" and not "Отменен" and not "Отклонен";

    public ICommand BackCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand AddOrderCommand { get; }
    public ICommand AcceptCommand { get; }
    public ICommand RejectCommand { get; }
    public ICommand ToPurchaseCommand { get; }
    public ICommand ToProductionCommand { get; }
    public ICommand ToConfirmCommand { get; }
    public ICommand ToControlCommand { get; }
    public ICommand ToReadyCommand { get; }
    public ICommand AddQualityCommand { get; }
    public ICommand DeleteOrderCommand { get; }
    public ICommand CancelOrderCommand { get; }
    public ICommand ToClosedCommand { get; }
    public ICommand PlanOrderCommand { get; }

    public OrdersViewModel(User user, Role role, DatabaseService db, Action back, Action? openCreate = null, Action<OrderItem>? openPlanning = null)
        : base(user, role, db)
    {
        _back = back;
        _openCreate = openCreate;
        _openPlanning = openPlanning;
        BackCommand = new RelayCommand(_back);
        RefreshCommand = new RelayCommand(() => _ = LoadAsync());
        AddOrderCommand = new RelayCommand(() => _openCreate?.Invoke(), () => CanAdd);
        AcceptCommand = new RelayCommand(() => _ = AcceptAsync());
        RejectCommand = new RelayCommand(() => _ = RejectAsync());
        ToPurchaseCommand = new RelayCommand(() => _ = ChangeAsync("Закупка"));
        ToProductionCommand = new RelayCommand(() => _ = ToProductionAsync());
        ToConfirmCommand = new RelayCommand(() => _ = ToConfirmAsync());
        ToControlCommand = new RelayCommand(() => _ = ChangeAsync("Контроль"));
        ToReadyCommand = new RelayCommand(() => _ = ToReadyAsync());
        AddQualityCommand = new RelayCommand(() => _ = AddQualityAsync());
        DeleteOrderCommand = new RelayCommand(() => _ = DeleteAsync());
        CancelOrderCommand = new RelayCommand(() => _ = ChangeAsync("Отменен"));
        ToClosedCommand = new RelayCommand(() => _ = ChangeAsync("Закрыт"));
        PlanOrderCommand = new RelayCommand(() => { if (SelectedOrder != null) _openPlanning?.Invoke(SelectedOrder); });
        _ = LoadAsync();
    }

    partial void OnSelectedFilterChanged(string value) => _ = LoadAsync();
    partial void OnSelectedOrderChanged(OrderItem? value)
    {
        _ = LoadHistoryAsync();
        _ = LoadDrawingsAsync();
        OrderCostText = value?.OrderCost?.ToString(CultureInfo.InvariantCulture) ?? "";
        PlannedDateText = value?.PlannedFinishDate?.ToString("dd.MM.yyyy") ?? "";
        OnPropertyChanged(nameof(ShowAccept));
        OnPropertyChanged(nameof(ShowReject));
        OnPropertyChanged(nameof(ShowToPurchase));
        OnPropertyChanged(nameof(ShowToProduction));
        OnPropertyChanged(nameof(ShowToClosed));
        OnPropertyChanged(nameof(ShowToConfirm));
        OnPropertyChanged(nameof(ShowToControl));
        OnPropertyChanged(nameof(ShowToReady));
        OnPropertyChanged(nameof(ShowQuality));
        OnPropertyChanged(nameof(ShowCustomerEdit));
        OnPropertyChanged(nameof(ShowCustomerDelete));
        OnPropertyChanged(nameof(ShowCustomerCancel));
        OnPropertyChanged(nameof(ShowPlanOrder));
    }

    private async Task LoadDrawingsAsync()
    {
        OrderDrawings.Clear();
        if (SelectedOrder == null) return;
        foreach (var d in await DbService.GetOrderDrawingsAsync(SelectedOrder.IdOrder))
            OrderDrawings.Add(d.FileName);
    }

    public async Task LoadAsync()
    {
        var list = await DbService.GetOrdersAsync(CurrentRole.Name, CurrentUser.IdUser, SelectedFilter);
        Orders.Clear();
        foreach (var o in list) Orders.Add(o);
        Message = $"Заказов: {list.Count}";
    }

    private async Task LoadHistoryAsync()
    {
        History.Clear();
        if (SelectedOrder == null || !ShowHistory) return;
        foreach (var h in await DbService.GetOrderHistoryAsync(SelectedOrder.IdOrder))
            History.Add(h);
    }

    private async Task AcceptAsync()
    {
        if (SelectedOrder == null) return;
        await DbService.ChangeOrderStatusAsync(SelectedOrder.IdOrder, "Составление спецификации", CurrentUser.IdUser, managerUserId: CurrentUser.IdUser);
        Message = "Заказ принят.";
        await LoadAsync();
    }

    private async Task RejectAsync()
    {
        if (SelectedOrder == null) return;
        if (string.IsNullOrWhiteSpace(RejectReason)) { Message = "Укажите причину отклонения."; return; }
        await DbService.ChangeOrderStatusAsync(SelectedOrder.IdOrder, "Отклонен", CurrentUser.IdUser, RejectReason);
        Message = "Заказ отклонён.";
        await LoadAsync();
    }

    private async Task ChangeAsync(string status)
    {
        if (SelectedOrder == null) return;
        await DbService.ChangeOrderStatusAsync(SelectedOrder.IdOrder, status, CurrentUser.IdUser);
        Message = $"Статус: {status}";
        await LoadAsync();
    }

    private async Task ToProductionAsync()
    {
        if (SelectedOrder == null) return;
        if (!await DbService.WriteOffMaterialsAsync(SelectedOrder.IdOrder))
        { Message = "Не хватает материалов на складе."; return; }
        await DbService.ChangeOrderStatusAsync(SelectedOrder.IdOrder, "Производство", CurrentUser.IdUser);
        Message = "В производство, материалы списаны.";
        await LoadAsync();
    }

    private async Task ToConfirmAsync()
    {
        if (SelectedOrder == null) return;
        if (!decimal.TryParse(OrderCostText, NumberStyles.Any, CultureInfo.InvariantCulture, out var cost))
        { Message = "Укажите стоимость числом."; return; }
        if (!DateOnly.TryParseExact(PlannedDateText, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
        { Message = "Дата: дд.мм.гггг"; return; }
        await DbService.SetOrderCostAndDateAsync(SelectedOrder.IdOrder, cost, dt, CurrentUser.IdUser);
        Message = "Отправлено на подтверждение.";
        await LoadAsync();
    }

    private async Task ToReadyAsync()
    {
        if (SelectedOrder == null) return;
        if (!await DbService.HasPositiveQualityChecksAsync(SelectedOrder.IdOrder))
        { Message = "Добавьте контроль качества с оценкой +"; return; }
        await DbService.ChangeOrderStatusAsync(SelectedOrder.IdOrder, "Готов", CurrentUser.IdUser);
        Message = "Статус: Готов";
        await LoadAsync();
    }

    private async Task AddQualityAsync()
    {
        if (SelectedOrder == null || string.IsNullOrWhiteSpace(QualityParameter)) return;
        await DbService.AddQualityCheckAsync(SelectedOrder.IdOrder, CurrentUser.IdUser, QualityParameter, QualityGrade, QualityComment);
        Message = "Запись контроля добавлена.";
        QualityParameter = "";
    }

    private async Task DeleteAsync()
    {
        if (SelectedOrder == null) return;
        await DbService.DeleteOrderAsync(SelectedOrder.IdOrder);
        Message = "Заказ удалён.";
        await LoadAsync();
    }
}
