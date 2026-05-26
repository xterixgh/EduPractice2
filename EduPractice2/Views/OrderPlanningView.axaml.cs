using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using EduPractice2.Services;
using EduPractice2.ViewModels;
using System.IO;
using System.Linq;

namespace EduPractice2.Views;

public partial class OrderPlanningView : UserControl
{
    public OrderPlanningView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => DrawGantt();
        Loaded += (_, _) => DrawGantt();
    }

    private void DrawGantt()
    {
        GanttCanvas.Children.Clear();
        if (DataContext is not OrderPlanningViewModel vm || vm.Schedule.Count == 0) return;

        var equipmentList = vm.Schedule.Select(s => s.EquipmentMarking).Distinct().ToList();
        var rowHeight = 36;
        var maxEnd = vm.Schedule.Max(s => s.EndMin);

        for (var row = 0; row < equipmentList.Count; row++)
        {
            var eq = equipmentList[row];
            var label = new TextBlock { Text = eq, FontSize = 11 };
            Canvas.SetLeft(label, 0);
            Canvas.SetTop(label, row * rowHeight + 8);
            GanttCanvas.Children.Add(label);

            foreach (var item in vm.Schedule.Where(s => s.EquipmentMarking == eq))
            {
                var bar = new Border
                {
                    Background = Brushes.SteelBlue,
                    Width = item.DurationMin * 2,
                    Height = 22
                };
                ToolTip.SetTip(bar, $"{item.ProductName} | {item.OperationName}");
                Canvas.SetLeft(bar, 110 + item.StartMin * 2);
                Canvas.SetTop(bar, row * rowHeight + 4);
                GanttCanvas.Children.Add(bar);
            }
        }

        GanttCanvas.Height = equipmentList.Count * rowHeight + 20;
        GanttCanvas.Width = 120 + maxEnd * 2 + 40;
    }

    private async void SaveFileClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not OrderPlanningViewModel vm) return;
        var top = TopLevel.GetTopLevel(this);
        if (top == null) return;

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Сохранить отчёт",
            SuggestedFileName = "report.txt"
        });
        if (file == null) return;

        await using var stream = await file.OpenWriteAsync();
        await using var writer = new StreamWriter(stream);
        await writer.WriteAsync(vm.ReportText);
    }
}
