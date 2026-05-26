using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EduPractice2.Models;
using EduPractice2.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace EduPractice2.ViewModels;

public partial class CreateOrderViewModel : ViewModelBase
{
    private readonly Action _back;
    private readonly Action _onSaved;

    [ObservableProperty] private ObservableCollection<Product> _products = new();
    [ObservableProperty] private Product? _selectedProduct;
    [ObservableProperty] private string _orderName = "";
    [ObservableProperty] private string _quantityText = "1";
    [ObservableProperty] private string _description = "";
    [ObservableProperty] private string? _message;
    [ObservableProperty] private ObservableCollection<string> _drawingNames = new();

    public List<(string FileName, byte[] FileData)> PendingDrawings { get; } = new();

    public ICommand BackCommand { get; }
    public ICommand SaveCommand { get; }

    public CreateOrderViewModel(User user, Role role, DatabaseService db, Action back, Action onSaved)
        : base(user, role, db)
    {
        _back = back;
        _onSaved = onSaved;
        BackCommand = new RelayCommand(_back);
        SaveCommand = new RelayCommand(() => _ = SaveAsync());
        _ = LoadProductsAsync();
    }

    private async Task LoadProductsAsync()
    {
        Products.Clear();
        foreach (var p in await DbService.GetProductsAsync())
            Products.Add(p);
        SelectedProduct = Products.FirstOrDefault();
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(OrderName)) { Message = "Укажите наименование"; return; }
        if (SelectedProduct == null) { Message = "Выберите изделие"; return; }
        if (!decimal.TryParse(QuantityText.Replace(',', '.'), System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var qty) || qty <= 0)
        { Message = "Количество > 0"; return; }

        await DbService.CreateOrderWithDrawingsAsync(CurrentUser.IdUser, OrderName.Trim(), SelectedProduct.IdProduct, qty, Description, PendingDrawings);
        Message = "Заказ создан.";
        _onSaved();
    }
}
