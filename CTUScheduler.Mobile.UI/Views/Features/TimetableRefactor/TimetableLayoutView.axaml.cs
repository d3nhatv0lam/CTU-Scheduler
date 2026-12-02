using System;
using System.IO;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CTUScheduler.Mobile.UI.Controls;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;
using CTUScheduler.Presentation.Services.Platform;
using CTUScheduler.Presentation.Shared.Behaviors;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;
using ReactiveUI.Avalonia;
using Ursa.Controls.OverlayShared;

namespace CTUScheduler.Mobile.UI.Views.Features.TimetableRefactor;

public partial class TimetableLayoutView : ReactiveUserControl<TimetableLayoutBaseViewModel>
{
    private const string ExportRenderClass = "export-render";
    private const string ShowOverviewClass = "show-overview";

    private readonly IFileExportService? _fileExportService;

    public TimetableLayoutView()
    {
        InitializeComponent();

        LayoutTabBar.ItemsSource = new[] { "Thời khóa biểu", "Tổng quan" };
        LayoutTabBar.SelectedIndex = 0;

        this.WhenActivated(disposables =>
        {
            var interactionRegistration = new SerialDisposable().DisposeWith(disposables);

            LayoutTabBar.GetObservable(SegmentedBar.SelectedIndexProperty)
                .Subscribe(index => Classes.Set(ShowOverviewClass, index == 1))
                .DisposeWith(disposables);

            this.WhenAnyValue(x => x.ViewModel)
                .Subscribe(vm =>
                {
                    interactionRegistration.Disposable = vm?.CopyToClipboardInteraction.RegisterHandler(async context =>
                    {
                        if (_fileExportService is null || ViewModel is not { } currentVm)
                        {
                            context.SetOutput(false);
                            return;
                        }

                        TimetableLayoutView? tempView = null;
                        try
                        {
                            tempView = new TimetableLayoutView
                            {
                                DataContext = currentVm,
                                Width = 1600,
                                Height = 1000
                            };
                            tempView.Classes.Add(ExportRenderClass);
                            tempView.Classes.Add(WindowSizeClassHelper.ExpandedClass);
                            tempView.Classes.Add(WindowSizeClassHelper.LandscapeClass);

                            var innerTimetable = tempView.FindControl<TimetableView>("InnerTimetableView");
                            innerTimetable?.Classes.Add(ExportRenderClass);

                            using var stream = new MemoryStream();
                            await currentVm.ControlRendererService.RenderToStreamAsync(
                                tempView,
                                stream,
                                width: 1600,
                                height: 1000,
                                scale: 1.5,
                                dpi: 144);

                            string safeName = string.IsNullOrWhiteSpace(currentVm.Name) ? "TKB" : currentVm.Name.Trim();
                            string fileName = $"{safeName}_{DateTime.Now:yyyyMMdd_HHmmss}.png";
                            var exportResult = await _fileExportService.ExportImageAsync(fileName, stream.ToArray());
                            context.SetOutput(exportResult.IsSuccess);
                        }
                        catch
                        {
                            context.SetOutput(false);
                        }
                        finally
                        {
                            if (tempView is not null)
                            {
                                tempView.DataContext = null;
                            }
                        }
                    });
                })
                .DisposeWith(disposables);
        });
    }

    [ActivatorUtilitiesConstructor]
    public TimetableLayoutView(IFileExportService? fileExportService = null) : this()
    {
        _fileExportService = fileExportService;
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        if (this.FindAncestorOfType<OverlayFeedbackElement>() is { } overlay)
        {
            overlay.Close();
            return;
        }

        if (TopLevel.GetTopLevel(this) is Window window)
        {
            window.Close();
        }
    }
}
