using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using EduPractice2.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace EduPractice2.Views;

public partial class WorkshopPlanningView : UserControl
{
    private Action _back = () => { };
    private List<DatabaseService.WorkshopPlanDto> _workshops = new();
    private List<PlanIcon> _planIcons = new();
    private List<DatabaseService.PlanItemDto> _backup = new();
    private Dictionary<string, Bitmap> _iconBitmaps = new();

    private string? _dragIconType;
    private PlanIcon? _moving;
    private PlanIcon? _selected;
    private Point _moveStart;
    private double _iconStartX, _iconStartY;
    private double _zoom = 1.0;

    public WorkshopPlanningView()
    {
        InitializeComponent();
        AddHandler(PointerReleasedEvent, GlobalPointerReleased, RoutingStrategies.Tunnel | RoutingStrategies.Bubble);
        Loaded += async (_, _) =>
        {
            if (DataContext is ViewModels.WorkshopPlanningViewModel vm)
                _back = vm.BackAction;
            LoadToolbarIcons();
            await LoadWorkshopsAsync();
        };
    }

    private void LoadToolbarIcons()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "WorkshopAssets", "icons");
        if (!Directory.Exists(folder))
        {
            MessageTextBlock.Text = "Папка WorkshopAssets/icons не найдена. Скопируйте иконки из проекта YchebnayaPractika.";
            return;
        }

        _iconBitmaps["Equipment"] = new Bitmap(Path.Combine(folder, "Equipment.png"));
        _iconBitmaps["Exit"] = new Bitmap(Path.Combine(folder, "Exit.jpg"));
        _iconBitmaps["FireExtinguisher"] = new Bitmap(Path.Combine(folder, "FireExtinguisher.png"));
        _iconBitmaps["FirstAid"] = new Bitmap(Path.Combine(folder, "FirstAid.png"));

        ToolEquipmentImage.Source = _iconBitmaps["Equipment"];
        ToolExitImage.Source = _iconBitmaps["Exit"];
        ToolFireImage.Source = _iconBitmaps["FireExtinguisher"];
        ToolFirstAidImage.Source = _iconBitmaps["FirstAid"];
    }

    private async Task LoadWorkshopsAsync()
    {
        _workshops = await App.DbService.GetWorkshopsForPlanningAsync();
        WorkshopComboBox.Items.Clear();
        foreach (var w in _workshops)
            WorkshopComboBox.Items.Add(w.WorkshopName);
        if (_workshops.Count > 0)
            WorkshopComboBox.SelectedIndex = 0;
    }

    private void WorkshopSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (WorkshopComboBox.SelectedIndex < 0 || WorkshopComboBox.SelectedIndex >= _workshops.Count) return;
        _ = LoadPlanAsync(_workshops[WorkshopComboBox.SelectedIndex]);
    }

    private async Task LoadPlanAsync(DatabaseService.WorkshopPlanDto workshop)
    {
        ClearPlanIcons();
        _selected = null;

        if (workshop.PlanImage != null && workshop.PlanImage.Length > 0)
        {
            using var ms = new MemoryStream(workshop.PlanImage);
            var bitmap = new Bitmap(ms);
            PlanBackgroundImage.Source = bitmap;
            PlanBackgroundImage.IsVisible = true;
            PlanCanvas.Width = bitmap.PixelSize.Width;
            PlanCanvas.Height = bitmap.PixelSize.Height;
        }
        else
        {
            PlanBackgroundImage.IsVisible = false;
            PlanCanvas.Width = 800;
            PlanCanvas.Height = 500;
            MessageTextBlock.Text = "Нет чертежа цеха в БД. Запустите sql/import_workshops_from_base.py";
        }

        var items = await App.DbService.GetWorkshopPlanItemsAsync(workshop.IdWorkshop);
        _backup = items.Select(i => new DatabaseService.PlanItemDto(i.Id, i.IconType, i.PosX, i.PosY)).ToList();
        foreach (var item in items)
            AddPlanIcon(item.IconType, (double)item.PosX, (double)item.PosY);

        if (workshop.PlanImage != null && workshop.PlanImage.Length > 0)
            MessageTextBlock.Text = "";
    }

    private void ClearPlanIcons()
    {
        foreach (var child in PlanCanvas.Children.Where(c => c != PlanBackgroundImage).ToList())
            PlanCanvas.Children.Remove(child);
        _planIcons.Clear();
    }

    private void AddPlanIcon(string iconType, double x, double y)
    {
        if (!_iconBitmaps.ContainsKey(iconType)) return;

        var image = new Image
        {
            Source = _iconBitmaps[iconType],
            Width = 36,
            Height = 36,
            Tag = iconType
        };
        image.PointerPressed += IconPointerPressed;
        image.PointerMoved += IconPointerMoved;
        image.PointerReleased += IconPointerReleased;

        Canvas.SetLeft(image, x);
        Canvas.SetTop(image, y);
        PlanCanvas.Children.Add(image);

        _planIcons.Add(new PlanIcon { IconType = iconType, ImageControl = image, X = x, Y = y });
    }

    private void ToolbarPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Border border) return;
        _dragIconType = border.Tag?.ToString();
        HighlightToolbar(border);
        e.Pointer.Capture(border);
    }

    private void HighlightToolbar(Border selected)
    {
        ToolEquipment.BorderThickness = new Avalonia.Thickness(1);
        ToolExit.BorderThickness = new Avalonia.Thickness(1);
        ToolFireExtinguisher.BorderThickness = new Avalonia.Thickness(1);
        ToolFirstAid.BorderThickness = new Avalonia.Thickness(1);
        selected.BorderThickness = new Avalonia.Thickness(3);
    }

    private void GlobalPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_dragIconType == null) return;

        var pos = e.GetCurrentPoint(PlanCanvas).Position;
        if (pos.X >= 0 && pos.Y >= 0 && pos.X <= PlanCanvas.Width && pos.Y <= PlanCanvas.Height)
            AddPlanIcon(_dragIconType, pos.X, pos.Y);

        _dragIconType = null;
        e.Pointer.Capture(null);
    }

    private void PlanCanvasPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_moving == null) return;
        var pos = e.GetCurrentPoint(PlanCanvas).Position;
        Canvas.SetLeft(_moving.ImageControl, _iconStartX + pos.X - _moveStart.X);
        Canvas.SetTop(_moving.ImageControl, _iconStartY + pos.Y - _moveStart.Y);
    }

    private void PlanCanvasPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_moving != null)
        {
            _moving.X = Canvas.GetLeft(_moving.ImageControl);
            _moving.Y = Canvas.GetTop(_moving.ImageControl);
            _moving = null;
            e.Pointer.Capture(null);
        }
    }

    private void IconPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Image image) return;
        _selected = _planIcons.FirstOrDefault(x => x.ImageControl == image);
        _moving = _selected;
        _moveStart = e.GetCurrentPoint(PlanCanvas).Position;
        _iconStartX = Canvas.GetLeft(image);
        _iconStartY = Canvas.GetTop(image);
        e.Pointer.Capture(image);
        e.Handled = true;
    }

    private void IconPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_moving == null) return;
        var pos = e.GetCurrentPoint(PlanCanvas).Position;
        Canvas.SetLeft(_moving.ImageControl, _iconStartX + pos.X - _moveStart.X);
        Canvas.SetTop(_moving.ImageControl, _iconStartY + pos.Y - _moveStart.Y);
    }

    private void IconPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_moving != null)
        {
            _moving.X = Canvas.GetLeft(_moving.ImageControl);
            _moving.Y = Canvas.GetTop(_moving.ImageControl);
            _moving = null;
        }
        e.Pointer.Capture(null);
    }

    private void DeleteSelectedClick(object? sender, RoutedEventArgs e)
    {
        if (_selected == null)
        {
            MessageTextBlock.Text = "Выберите значок на схеме.";
            return;
        }
        PlanCanvas.Children.Remove(_selected.ImageControl);
        _planIcons.Remove(_selected);
        _selected = null;
        MessageTextBlock.Text = "Значок удалён.";
    }

    private async void SaveClick(object? sender, RoutedEventArgs e)
    {
        if (WorkshopComboBox.SelectedIndex < 0) return;
        var w = _workshops[WorkshopComboBox.SelectedIndex];
        var items = _planIcons.Select(i => new DatabaseService.PlanItemDto(null, i.IconType, (decimal)i.X, (decimal)i.Y));
        await App.DbService.SaveWorkshopPlanItemsAsync(w.IdWorkshop, items);
        MessageTextBlock.Text = "План сохранён.";
        await LoadPlanAsync(w);
    }

    private void CancelClick(object? sender, RoutedEventArgs e)
    {
        if (WorkshopComboBox.SelectedIndex < 0) return;
        ClearPlanIcons();
        _selected = null;
        foreach (var item in _backup)
            AddPlanIcon(item.IconType, (double)item.PosX, (double)item.PosY);
        _dragIconType = null;
        MessageTextBlock.Text = "Изменения отменены.";
    }

    private ScaleTransform Zoom => (ScaleTransform)ZoomGrid.RenderTransform!;

    private void ZoomInClick(object? sender, RoutedEventArgs e)
    {
        _zoom = Math.Min(2.5, _zoom + 0.1);
        Zoom.ScaleX = _zoom;
        Zoom.ScaleY = _zoom;
    }

    private void ZoomOutClick(object? sender, RoutedEventArgs e)
    {
        _zoom = Math.Max(0.5, _zoom - 0.1);
        Zoom.ScaleX = _zoom;
        Zoom.ScaleY = _zoom;
    }

    private void BackClick(object? sender, RoutedEventArgs e) => _back();

    private class PlanIcon
    {
        public string IconType = "";
        public Image ImageControl = null!;
        public double X, Y;
    }
}
