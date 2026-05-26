using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using EduPractice2.ViewModels;
using System.IO;

namespace EduPractice2.Views;

public partial class PrintReportView : UserControl
{
    public PrintReportView() => InitializeComponent();

    private void BackClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is PrintReportViewModel vm) vm.BackAction();
    }

    private async void SaveFileClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not PrintReportViewModel vm) return;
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
