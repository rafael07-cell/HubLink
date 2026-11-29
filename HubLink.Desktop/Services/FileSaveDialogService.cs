using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using System.Threading.Tasks;

namespace HubLink.Desktop.Services;

/// <summary>Lets the ViewModel ask for a save location without knowing anything about windows.</summary>
public interface IFileSaveDialogService
{
    /// <summary>Returns the chosen path, or null when the user cancels.</summary>
    Task<string?> PickCsvPathAsync(string suggestedFileName);
}

public sealed class FileSaveDialogService : IFileSaveDialogService
{
    public async Task<string?> PickCsvPathAsync(string suggestedFileName)
    {
        if (Avalonia.Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: { } window })
            return null;

        var file = await window.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export shipments to CSV",
            SuggestedFileName = suggestedFileName,
            DefaultExtension = "csv",
            FileTypeChoices = new[] { new FilePickerFileType("CSV file") { Patterns = new[] { "*.csv" } } }
        });

        return file?.TryGetLocalPath();
    }
}
