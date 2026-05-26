using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EduPractice2.Models;
using EduPractice2.Services;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;

namespace EduPractice2.ViewModels;

public partial class ComponentsViewModel : ViewModelBase
{
    private readonly Action _back;

    [ObservableProperty] private ObservableCollection<ComponentItem> _items = new();
    [ObservableProperty] private ComponentItem? _selected;
    [ObservableProperty] private string _article = "";
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _type = "Механика";
    [ObservableProperty] private string _unit = "шт";
    [ObservableProperty] private string _stock = "0";
    [ObservableProperty] private string _price = "0";
    [ObservableProperty] private string? _message;

    public ICommand BackCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand NewCommand { get; }

    public ComponentsViewModel(User user, Role role, DatabaseService db, Action back) : base(user, role, db)
    {
        _back = back;
        BackCommand = new RelayCommand(_back);
        RefreshCommand = new RelayCommand(() => _ = LoadAsync());
        SaveCommand = new RelayCommand(() => _ = SaveAsync());
        DeleteCommand = new RelayCommand(() => _ = DeleteAsync());
        NewCommand = new RelayCommand(ClearForm);
        _ = LoadAsync();
    }

    partial void OnSelectedChanged(ComponentItem? value)
    {
        if (value == null) return;
        Article = value.Article; Name = value.ComponentName; Type = value.ComponentType;
        Unit = value.UnitName; Stock = value.QuantityInStock.ToString(); Price = value.PurchasePrice.ToString();
    }

    private async Task LoadAsync()
    {
        Items.Clear();
        foreach (var c in await DbService.GetComponentsAsync()) Items.Add(c);
    }

    private async Task SaveAsync()
    {
        if (!decimal.TryParse(Stock.Replace(',', '.'), out var q)) q = 0;
        if (!decimal.TryParse(Price.Replace(',', '.'), out var p)) p = 0;
        await DbService.SaveComponentAsync(new ComponentItem
        {
            IdComponent = Selected?.IdComponent ?? 0,
            Article = Article, ComponentName = Name, ComponentType = Type,
            UnitName = Unit, QuantityInStock = q, PurchasePrice = p
        });
        Message = "Сохранено";
        await LoadAsync();
    }

    private async Task DeleteAsync()
    {
        if (Selected == null) return;
        await DbService.DeleteComponentAsync(Selected.IdComponent);
        ClearForm();
        await LoadAsync();
    }

    private void ClearForm()
    {
        Selected = null;
        Article = ""; Name = ""; Type = "Механика"; Unit = "шт"; Stock = "0"; Price = "0";
    }
}
