using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using EduPractice2.ViewModels;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace EduPractice2.Views;

public partial class CreateOrderView : UserControl
{
    public CreateOrderView() => InitializeComponent();

    private async void AddDrawingClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not CreateOrderViewModel vm) return;
        var top = TopLevel.GetTopLevel(this);
        if (top == null) return;

        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Выберите файл чертежа",
            AllowMultiple = true,
            FileTypeFilter = new List<FilePickerFileType>
            {
                new("Документы") { Patterns = new[] { "*.pdf", "*.png", "*.jpg", "*.jpeg", "*.dwg" } }
            }
        });

        foreach (var file in files)
        {
            await using var stream = await file.OpenReadAsync();
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory);
            var name = file.Name;
            vm.PendingDrawings.Add((name, memory.ToArray()));
            vm.DrawingNames.Add(name);
        }
    }
}
