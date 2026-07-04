using Avalonia.Controls;
using Avalonia.Platform.Storage;
using ReserveForce.App.ViewModels;

namespace ReserveForce.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private async void ChooseWorkbook_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Chọn file nhập template chính thức",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Excel")
                {
                    Patterns = ["*.xlsx"]
                }
            ]
        });

        if (files.Count > 0)
        {
            viewModel.WorkbookPath = files[0].Path.LocalPath;
        }
    }

    private async void ChooseLegacyWorkbook_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Chọn file Excel khác mẫu",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Excel")
                {
                    Patterns = ["*.xlsx"]
                }
            ]
        });

        if (files.Count > 0)
        {
            viewModel.LegacyWorkbookPath = files[0].Path.LocalPath;
        }
    }

    private async void ChooseOcrFile_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Chọn file scan/PDF/ảnh",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Scan/PDF/ảnh")
                {
                    Patterns = ["*.pdf", "*.png", "*.jpg", "*.jpeg"]
                }
            ]
        });

        if (files.Count > 0)
        {
            viewModel.OcrFilePath = files[0].Path.LocalPath;
        }
    }

    private async void ChooseDatabase_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Mở database SQLite",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("SQLite database")
                {
                    Patterns = ["*.db"]
                }
            ]
        });

        if (files.Count > 0)
        {
            viewModel.DatabasePath = files[0].Path.LocalPath;
        }
    }

    private async void ChooseExport_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Chọn file template xuất",
            SuggestedFileName = "qndb-export.xlsx",
            DefaultExtension = "xlsx",
            FileTypeChoices =
            [
                new FilePickerFileType("Excel")
                {
                    Patterns = ["*.xlsx"]
                }
            ]
        });

        if (file is not null)
        {
            viewModel.ExportPath = file.Path.LocalPath;
        }
    }

    private async void ChooseExportTemplate_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Chọn template chính thức để xuất",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Excel")
                {
                    Patterns = ["*.xlsx"]
                }
            ]
        });

        if (files.Count > 0)
        {
            viewModel.ExportTemplatePath = files[0].Path.LocalPath;
        }
    }
}
