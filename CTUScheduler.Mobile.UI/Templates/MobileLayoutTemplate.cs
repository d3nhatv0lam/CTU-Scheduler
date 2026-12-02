using Avalonia.Controls;
using Avalonia.Controls.Templates;
using CTUScheduler.Mobile.UI.Services.Dialogs;
using CTUScheduler.Mobile.UI.Views.Features.TimetableRefactor;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;
using CTUScheduler.Presentation.Services.Platform;
using Microsoft.Extensions.Logging;

namespace CTUScheduler.Mobile.UI.Templates;

public sealed class MobileLayoutTemplate : IDataTemplate
{
    private readonly IFileExportService? _fileExportService;
    private readonly IMobileModalStackHost? _modalStackHost;
    private readonly ILogger<TimetableLayoutView>? _logger;

    public MobileLayoutTemplate(
        IFileExportService? fileExportService = null,
        IMobileModalStackHost? modalStackHost = null,
        ILogger<TimetableLayoutView>? logger = null)
    {
        _fileExportService = fileExportService;
        _modalStackHost = modalStackHost;
        _logger = logger;
    }

    public bool Match(object? data) => data is TimetableLayoutBaseViewModel;

    public Control? Build(object? param) =>
        new TimetableLayoutView(_fileExportService, _modalStackHost, _logger);
}
