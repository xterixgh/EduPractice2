using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EduPractice2.Models;
using EduPractice2.Services;
using System.Windows.Input;

namespace EduPractice2.ViewModels;

public partial class CustomerWindowViewModel : ViewModelBase
{
    private readonly MainWindowViewModel _main;

    [ObservableProperty] private ViewModelBase? _childViewModel;
    [ObservableProperty] private bool _showMenu = true;

    public string UserRoleName => CurrentRole?.Name ?? "";
    public ICommand LogoutCommand { get; }
    public ICommand OpenOrdersCommand { get; }
    public ICommand BackToMenuCommand { get; }

    public CustomerWindowViewModel(User user, Role role, DatabaseService db, MainWindowViewModel main)
        : base(user, role, db)
    {
        _main = main;
        LogoutCommand = new RelayCommand(Logout);
        OpenOrdersCommand = new RelayCommand(OpenOrders);
        BackToMenuCommand = new RelayCommand(BackToMenu);
    }

    private void OpenOrders()
    {
        ShowMenu = false;
        ShowOrdersScreen();
    }

    private void ShowOrdersScreen()
    {
        ChildViewModel = new OrdersViewModel(CurrentUser, CurrentRole, DbService, BackToMenu, ShowCreateOrder);
    }

    private void ShowCreateOrder()
    {
        ChildViewModel = new CreateOrderViewModel(CurrentUser, CurrentRole, DbService, ShowOrdersScreen, ShowOrdersScreen);
    }

    private void BackToMenu()
    {
        ChildViewModel = null;
        ShowMenu = true;
    }

    private void Logout()
    {
        App.CurrentUser = null;
        App.CurrentRole = null;
        _main.NavigateToLogin();
    }
}
