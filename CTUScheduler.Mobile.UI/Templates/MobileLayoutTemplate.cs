using Avalonia.Controls;
using Avalonia.Controls.Templates;
using CTUScheduler.Mobile.UI.Views.Features.TimetableRefactor;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;
using CTUScheduler.Presentation.Services.Platform;

namespace CTUScheduler.Mobile.UI.Templates;

public sealed class MobileLayoutTemplate : IDataTemplate
{
    private readonly IFileExportService? _fileExportService;

    public MobileLayoutTemplate(IFileExportService? fileExportService = null)
    {
        _fileExportService = fileExportService;
    }

    public bool Match(object? data) => data is TimetableLayoutBaseViewModel;

    public Control? Build(object? param) => new TimetableLayoutView(_fileExportService);
}
