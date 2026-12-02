using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Layout;
using Avalonia.Media;
using CTUScheduler.Presentation.Features.CrashReport.ViewModels;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Shells;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Services.UserInteractionService.Models.Dialogs;
using CTUScheduler.Presentation.Services.ViewContext.Interfaces;
using Microsoft.Extensions.Logging;
using ReactiveUI;
using Ursa.Common;
using Ursa.Controls;
using Ursa.Controls.Options;
using DialogOptions = CTUScheduler.Presentation.Services.UserInteractionService.Models.Dialogs.DialogOptions;

namespace CTUScheduler.Mobile.UI.Services.Dialogs;

public sealed class MobileDialogService : IDialogService
{
    private readonly IViewContextService _viewContextService;
    private readonly IViewLocator _viewLocator;
    private readonly ILogger<MobileDialogService> _logger;

    public MobileDialogService(
        IViewContextService viewContextService,
        IViewLocator viewLocator,
        ILogger<MobileDialogService> logger)
    {
        _viewContextService = viewContextService;
        _viewLocator = viewLocator;
        _logger = logger;
    }

    public Task ShowAlert(string title, string message)
    {
        _logger.LogWarning("ShowAlert is not implemented on MobileDialogService: {Title}", title);
        return Task.CompletedTask;
    }

    public Task<bool> ShowConfirm(string title, string message)
    {
        _logger.LogWarning("ShowConfirm is not implemented on MobileDialogService: {Title}", title);
        return Task.FromResult(false);
    }

    public void Show<TViewModel>(TViewModel viewModel, in DialogOptions options = default) where TViewModel : class
    {
        bool isFullScreen = ShouldUseFullScreen(viewModel, in options);
        Control? control = GetControl(viewModel, in options, isFullScreen);
        if (control is null)
            throw new InvalidOperationException($"Không tìm thấy View cho {typeof(TViewModel).Name}");

        Action? onClosed = options.OnClosed;
        if (onClosed is not null)
        {
            control.Unloaded += (_, _) => onClosed();
        }

        OverlayDialog.ShowStandard(
            control,
            viewModel,
            hostId: options.HostId,
            options: MapOptions(in options, isFullScreen));
    }

    public Task<TResult?> ShowModal<TViewModel, TResult>(TViewModel viewModel, in DialogOptions options = default)
        where TViewModel : class
    {
        bool isFullScreen = ShouldUseFullScreen(viewModel, in options);
        Control? control = GetControl(viewModel, in options, isFullScreen);
        if (control is null)
        {
            return Task.FromException<TResult?>(
                new InvalidOperationException($"Không tìm thấy View cho {typeof(TViewModel).Name}"));
        }

        Action? onClosed = options.OnClosed;
        if (onClosed is not null)
        {
            control.Unloaded += (_, _) => onClosed();
        }

        return OverlayDialog.ShowCustomAsync<TResult>(
            control,
            viewModel,
            hostId: options.HostId,
            options: MapOptions(in options, isFullScreen));
    }

    public Task<TResult?> ShowWindowDialog<TViewModel, TResult>(
        TViewModel viewModel,
        in WindowDialogOptions options = default) where TViewModel : class
    {
        var fallbackOptions = new DialogOptions
        {
            Title = options.Title,
            StyleClass = options.StyleClass,
            OnClosed = options.OnClosed,
            SizeMode = options.SizeMode,
            Width = options.Width,
            Height = options.Height,
            Buttons = options.Buttons,
            IsCloseButtonVisible = false,
            CanDragMove = false,
            CanResize = false
        };

        return ShowModal<TViewModel, TResult>(viewModel, in fallbackOptions);
    }

    private static bool ShouldUseFullScreen<TViewModel>(TViewModel viewModel, in DialogOptions options)
        where TViewModel : class
    {
        if (options.FullScreen || options.SizeMode == DialogSizeMode.Responsive)
            return true;

        return viewModel is SchedulingDialogViewModel or TimetableLayoutBaseViewModel;
    }

    private Control? GetControl<TViewModel>(TViewModel viewModel, in DialogOptions options, bool isFullScreen)
    {
        Control? control = ResolveControl(viewModel);
        if (control is null)
            return null;

        if (isFullScreen)
        {
            return CreateFullScreenWrapper(control);
        }

        if (options.SizeMode == DialogSizeMode.Absolute)
        {
            return new Border
            {
                Child = control,
                Width = options.Width ?? double.NaN,
                Height = options.Height ?? double.NaN
            };
        }

        return control;
    }

    private Border CreateFullScreenWrapper(Control control)
    {
        control.HorizontalAlignment = HorizontalAlignment.Stretch;
        control.VerticalAlignment = VerticalAlignment.Stretch;

        TopLevel? topLevel = _viewContextService.CurrentTopLevel;
        Border wrapper;

        if (topLevel is not null)
        {
            wrapper = new Border
            {
                Child = control,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                Background = Brushes.Transparent,
                [!Layoutable.WidthProperty] = new Binding("ClientSize")
                {
                    Source = topLevel,
                    Converter = new FuncValueConverter<Size, double>(static s => Math.Max(0d, s.Width))
                },
                [!Layoutable.HeightProperty] = new Binding("ClientSize")
                {
                    Source = topLevel,
                    Converter = new FuncValueConverter<Size, double>(static s => Math.Max(0d, s.Height))
                }
            };
        }
        else
        {
            wrapper = new Border
            {
                Child = control,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                Background = Brushes.Transparent,
                [!Layoutable.WidthProperty] = new Binding("ClientSize")
                {
                    RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor)
                    {
                        AncestorType = typeof(TopLevel)
                    },
                    Converter = new FuncValueConverter<Size, double>(static s => Math.Max(0d, s.Width))
                },
                [!Layoutable.HeightProperty] = new Binding("ClientSize")
                {
                    RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor)
                    {
                        AncestorType = typeof(TopLevel)
                    },
                    Converter = new FuncValueConverter<Size, double>(static s => Math.Max(0d, s.Height))
                }
            };
        }

        wrapper.DetachedFromVisualTree += (_, _) =>
        {
            wrapper.ClearValue(Layoutable.WidthProperty);
            wrapper.ClearValue(Layoutable.HeightProperty);
        };

        return wrapper;
    }

    private Control? ResolveControl<TViewModel>(TViewModel viewModel)
    {
        var dataTemplate = Application.Current?.DataTemplates.FirstOrDefault(t => t.Match(viewModel));
        return dataTemplate is not null
            ? dataTemplate.Build(viewModel)
            : _viewLocator.ResolveView(viewModel) as Control;
    }

    private OverlayDialogOptions MapOptions(in DialogOptions options, bool isFullScreen)
    {
        string styleClasses = isFullScreen
            ? "mobile-fullscreen-cover background-transparent"
            : "mobile-alert-dialog background-transparent";

        if (!string.IsNullOrWhiteSpace(options.StyleClass))
        {
            styleClasses = $"{styleClasses} {options.StyleClass}";
        }

        return new OverlayDialogOptions
        {
            Title = string.Empty,
            FullScreen = isFullScreen,
            HorizontalAnchor = isFullScreen ? HorizontalPosition.Left : HorizontalPosition.Center,
            VerticalAnchor = isFullScreen ? VerticalPosition.Top : VerticalPosition.Center,
            HorizontalOffset = isFullScreen ? 0 : options.HorizontalOffset,
            VerticalOffset = isFullScreen ? 0 : options.VerticalOffset,
            Buttons = DialogButton.None,
            IsCloseButtonVisible = false,
            CanLightDismiss = isFullScreen ? false : options.CanLightDismiss,
            CanDragMove = false,
            CanResize = false,
            StyleClass = styleClasses,
            TopLevelHashCode = options.HostId is null
                ? _viewContextService.CurrentTopLevel?.GetHashCode()
                : null
        };
    }
}
