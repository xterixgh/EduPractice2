using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EduPractice2.Models;
using EduPractice2.Services;
using System;
using System.Threading.Tasks;
using System.Windows.Input;

namespace EduPractice2.ViewModels;

public partial class StockReportViewModel : ViewModelBase
{
    private readonly Action _back;

    [ObservableProperty] private string _reportText = "";
    [ObservableProperty] private string? _message;

    private readonly Action<string, string>? _openPrint;

    public ICommand BackCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand SaveFileCommand { get; }

    public StockReportViewModel(User user, Role role, DatabaseService db, Action back, Action<string, string>? openPrint = null) : base(user, role, db)
    {
        _back = back;
        _openPrint = openPrint;
        BackCommand = new RelayCommand(_back);
        RefreshCommand = new RelayCommand(() => _ = LoadAsync());
        SaveFileCommand = new RelayCommand(() => _openPrint?.Invoke("Отчёт по складу", ReportText));
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        ReportText = await DbService.BuildStockReportAsync();
        Message = "Отчёт обновлён";
    }
}
