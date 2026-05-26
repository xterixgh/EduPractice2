using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EduPractice2.Models;
using EduPractice2.Services;
using System.Windows.Input;

namespace EduPractice2.ViewModels;

public partial class ManagerWindowViewModel : ViewModelBase
{
    private readonly MainWindowViewModel _main;

    [ObservableProperty] private ViewModelBase? _childViewModel;
    [ObservableProperty] private bool _showMenu = true;

    public string UserRoleName => CurrentRole?.Name ?? "";
    public ICommand LogoutCommand { get; }
    public ICommand OpenOrdersCommand { get; }
    public ICommand OpenStockReportCommand { get; }
    public ICommand BackToMenuCommand { get; }

    public ManagerWindowViewModel(User user, Role role, DatabaseService db, MainWindowViewModel main)
        : base(user, role, db)
    {
        _main = main;
        LogoutCommand = new RelayCommand(Logout);
        OpenOrdersCommand = new RelayCommand(OpenOrders);
        OpenStockReportCommand = new RelayCommand(OpenStockReportScreen);
        BackToMenuCommand = new RelayCommand(BackToMenu);
    }

    private void OpenOrders()
    {
        ShowMenu = false;
        ChildViewModel = new OrdersViewModel(CurrentUser, CurrentRole, DbService, BackToMenu, null, OpenPlanning);
    }

    private void OpenStockReportScreen()
    {
        ShowMenu = false;
        ChildViewModel = new StockReportViewModel(CurrentUser, CurrentRole, DbService, BackToMenu,
            (t, txt) => ChildViewModel = new PrintReportViewModel(CurrentUser, CurrentRole, DbService, t, txt, OpenStockReportScreen));
    }

    private void OpenPlanning(OrderItem order)
    {
        ChildViewModel = new OrderPlanningViewModel(CurrentUser, CurrentRole, DbService, order, OpenOrders,
            (title, text) => ChildViewModel = new PrintReportViewModel(CurrentUser, CurrentRole, DbService, title, text, OpenOrders));
    }

    private void BackToMenu() { ChildViewModel = null; ShowMenu = true; }

    private void Logout()
    {
        App.CurrentUser = null;
        App.CurrentRole = null;
        _main.NavigateToLogin();
    }
}
