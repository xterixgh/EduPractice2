using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EduPractice2.Models;
using EduPractice2.Services;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace EduPractice2.ViewModels;

public partial class SpecificationViewModel : ViewModelBase
{
    private readonly Action _back;

    [ObservableProperty] private ObservableCollection<Product> _products = new();
    [ObservableProperty] private Product? _selectedProduct;
    [ObservableProperty] private ObservableCollection<string> _lines = new();
    [ObservableProperty] private string? _message;

    public ICommand BackCommand { get; }
    public ICommand RefreshCommand { get; }

    public SpecificationViewModel(User user, Role role, DatabaseService db, Action back) : base(user, role, db)
    {
        _back = back;
        BackCommand = new RelayCommand(_back);
        RefreshCommand = new RelayCommand(() => _ = LoadSpecAsync());
        _ = InitAsync();
    }

    private async Task InitAsync()
    {
        Products.Clear();
        foreach (var p in await DbService.GetProductsAsync()) Products.Add(p);
        SelectedProduct = Products.FirstOrDefault();
    }

    partial void OnSelectedProductChanged(Product? value) => _ = LoadSpecAsync();

    private async Task LoadSpecAsync()
    {
        Lines.Clear();
        if (SelectedProduct == null) return;
        foreach (var line in await DbService.GetSpecLinesAsync(SelectedProduct.IdProduct))
            Lines.Add(line);
        Message = $"Спецификация: {SelectedProduct.ProductName}";
    }
}
