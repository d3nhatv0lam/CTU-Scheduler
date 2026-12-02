using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Layout;
using Avalonia.Media;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Shells;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Services.UserInteractionService.Models.Dialogs;
using CTUScheduler.Presentation.Services.ViewContext.Interfaces;
using CTUScheduler.Presentation.Shared.Dialogs.ViewModels;
using CTUScheduler.Presentation.Shared.Interfaces;
using CTUScheduler.Presentation.Shared.Models.Identifiers;
using Irihi.Avalonia.Shared.Contracts;
using Microsoft.Extensions.Logging;
using ReactiveUI;
using Ursa.Common;
using Ursa.Controls;
using Ursa.Controls.Options;
using DialogOptions = CTUScheduler.Presentation.Services.UserInteractionService.Models.Dialogs.DialogOptions;

namespace CTUScheduler.Mobile.UI.Services.Dialogs;

public sealed class MobileDialogService(
    IViewContextService viewContextService,
    IViewLocator viewLocator,
    IBackNavigationCoordinator backNavigationCoordinator,
    ILogger<MobileDialogService> logger) : IDialogService, IMobileModalStackHost
{
    private const int FullScreenModalBackPriority = 200;

    private readonly IViewContextService _viewContextService = viewContextService;
    private readonly IViewLocator _viewLocator = viewLocator;
    private readonly IBackNavigationCoordinator _backNavigationCoordinator = backNavigationCoordinator;
    private readonly ILogger<MobileDialogService> _logger = logger;
    private readonly List<ModalEntry> _modalStack = [];
    private Panel? _hostPanel;

    public void AttachHost(Panel hostPanel)
    {
        ArgumentNullException.ThrowIfNull(hostPanel);
        _hostPanel = hostPanel;
        _hostPanel.IsVisible = _modalStack.Count > 0;
    }

    public void DetachHost(Panel hostPanel)
    {
        if (!ReferenceEquals(_hostPanel, hostPanel))
            return;

        ClearAll();
        _hostPanel = null;
    }

    public bool TryClose(Control view)
    {
        ArgumentNullException.ThrowIfNull(view);
        ModalEntry? entry = _modalStack.LastOrDefault(e => ReferenceEquals(e.View, view));
        if (entry is null)
            return false;

        CloseEntry(entry, null);
        return true;
    }

    public void ClearAll()
    {
        if (_modalStack.Count == 0)
        {
            if (_hostPanel is not null)
                _hostPanel.IsVisible = false;
            return;
        }

        ModalEntry[] snapshot = [.. _modalStack];
        for (int i = snapshot.Length - 1; i >= 0; i--)
        {
            CloseEntry(snapshot[i], null);
        }
    }

    public async Task ShowAlert(string title, string message)
    {
        using var confirmVm = new ConfirmDialogViewModel
        {
            Title = title,
            Message = message,
            ConfirmText = "Đóng",
            CancelText = string.Empty,
            IsDestructive = false
        };

        await ShowModal<ConfirmDialogViewModel, bool>(confirmVm, CreateAlertOptions());
    }

    public async Task<bool> ShowConfirm(string title, string message)
    {
        using var confirmVm = new ConfirmDialogViewModel
        {
            Title = title,
            Message = message,
            ConfirmText = "Xác nhận",
            CancelText = "Hủy",
            IsDestructive = false
        };

        return await ShowModal<ConfirmDialogViewModel, bool>(confirmVm, CreateAlertOptions());
    }

    public void Show<TViewModel>(TViewModel viewModel, in DialogOptions options = default) where TViewModel : class
    {
        bool isFullScreen = ShouldUseFullScreen(viewModel, in options);
        Control? control = ResolveControl(viewModel);
        if (control is null)
            throw new InvalidOperationException($"Không tìm thấy View cho {typeof(TViewModel).Name}");

        if (isFullScreen && _hostPanel is not null)
        {
            _ = PushFullScreenStackAsync<TViewModel, object?>(control, viewModel, options.OnClosed);
            return;
        }

        Control hostControl = WrapOverlayControl(control, in options, isFullScreen);
        AttachOverlayClosedHook(hostControl, options.OnClosed);
        OverlayDialog.ShowStandard(hostControl, viewModel, hostId: options.HostId, options: MapOptions(in options, isFullScreen));
    }

    public Task<TResult?> ShowModal<TViewModel, TResult>(TViewModel viewModel, in DialogOptions options = default)
        where TViewModel : class
    {
        bool isFullScreen = ShouldUseFullScreen(viewModel, in options);
        Control? control = ResolveControl(viewModel);
        if (control is null)
        {
            return Task.FromException<TResult?>(
                new InvalidOperationException($"Không tìm thấy View cho {typeof(TViewModel).Name}"));
        }

        if (isFullScreen && _hostPanel is not null)
            return PushFullScreenStackAsync<TViewModel, TResult>(control, viewModel, options.OnClosed);

        Control hostControl = WrapOverlayControl(control, in options, isFullScreen);
        AttachOverlayClosedHook(hostControl, options.OnClosed);
        return OverlayDialog.ShowCustomAsync<TResult>(hostControl, viewModel, hostId: options.HostId, options: MapOptions(in options, isFullScreen));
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

    private Task<TResult?> PushFullScreenStackAsync<TViewModel, TResult>(
        Control control,
        TViewModel viewModel,
        Action? onClosed) where TViewModel : class
    {
        Panel hostPanel = _hostPanel!;
        var tcs = new TaskCompletionSource<TResult?>(TaskCreationOptions.RunContinuationsAsynchronously);

        control.DataContext = viewModel;
        control.HorizontalAlignment = HorizontalAlignment.Stretch;
        control.VerticalAlignment = VerticalAlignment.Stretch;

        var entry = new ModalEntry(control, onClosed, result =>
        {
            tcs.TrySetResult(result is TResult typed ? typed : default);
        });

        WireCloseSignals(entry, viewModel);
        entry.BackRegistration = _backNavigationCoordinator.RegisterHandler(
            FullScreenModalBackPriority,
            () => HandleBackForEntry(entry));

        _modalStack.Add(entry);
        hostPanel.Children.Add(control);
        hostPanel.IsVisible = true;
        _logger.LogDebug("Pushed {ViewModelType} onto mobile modal stack (Depth={Depth})", typeof(TViewModel).Name, _modalStack.Count);

        return tcs.Task;
    }

    private void WireCloseSignals(ModalEntry entry, object viewModel)
    {
        if (viewModel is IDialogContext dialogContext)
        {
            void OnDialogRequestClose(object? _, object? result) => CloseEntry(entry, result);
            dialogContext.RequestClose += OnDialogRequestClose;
            entry.DetachCloseSignals += () => dialogContext.RequestClose -= OnDialogRequestClose;
        }

        if (viewModel is IRequestClose requestClose)
        {
            void OnActionRequestClose(object? result) => CloseEntry(entry, result);
            requestClose.RequestClose += OnActionRequestClose;
            entry.DetachCloseSignals += () => requestClose.RequestClose -= OnActionRequestClose;
        }
    }

    private bool HandleBackForEntry(ModalEntry entry)
    {
        if (_modalStack.Count == 0 || !ReferenceEquals(_modalStack[^1], entry))
            return false;

        CloseEntry(entry, null);
        return true;
    }

    private void CloseEntry(ModalEntry entry, object? result)
    {
        if (!_modalStack.Remove(entry))
            return;

        entry.DetachCloseSignals?.Invoke();
        entry.BackRegistration?.Dispose();
        _hostPanel?.Children.Remove(entry.View);

        if (_hostPanel is not null)
            _hostPanel.IsVisible = _modalStack.Count > 0;

        entry.View.DataContext = null;
        entry.OnClosed?.Invoke();
        entry.Complete(result);
        _logger.LogDebug("Closed modal stack entry (RemainingDepth={Depth})", _modalStack.Count);
    }

    private static DialogOptions CreateAlertOptions() => new()
    {
        SizeMode = DialogSizeMode.Content,
        CanLightDismiss = true,
        IsCloseButtonVisible = false,
        HostId = DialogIds.Root
    };

    private static bool ShouldUseFullScreen<TViewModel>(TViewModel viewModel, in DialogOptions options)
        where TViewModel : class
    {
        if (options.FullScreen || options.SizeMode == DialogSizeMode.Responsive)
            return true;

        return viewModel is SchedulingDialogViewModel or TimetableLayoutBaseViewModel;
    }

    private static void AttachOverlayClosedHook(Control control, Action? onClosed)
    {
        if (onClosed is null)
            return;

        control.Unloaded += (_, _) => onClosed();
    }

    private Control WrapOverlayControl(Control control, in DialogOptions options, bool isFullScreen)
    {
        if (isFullScreen)
            return CreateFullScreenWrapper(control);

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
        Border wrapper = topLevel is not null
            ? CreateClientSizeBoundWrapper(control, new Binding("ClientSize") { Source = topLevel })
            : CreateClientSizeBoundWrapper(control, new Binding("ClientSize")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TopLevel) }
            });

        wrapper.DetachedFromVisualTree += (_, _) =>
        {
            wrapper.ClearValue(Layoutable.WidthProperty);
            wrapper.ClearValue(Layoutable.HeightProperty);
        };

        return wrapper;
    }

    private static Border CreateClientSizeBoundWrapper(Control control, Binding sizeBinding) => new()
    {
        Child = control,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        VerticalAlignment = VerticalAlignment.Stretch,
        Background = Brushes.Transparent,
        [!Layoutable.WidthProperty] = CloneWithConverter(sizeBinding, static s => Math.Max(0d, s.Width)),
        [!Layoutable.HeightProperty] = CloneWithConverter(sizeBinding, static s => Math.Max(0d, s.Height))
    };

    private static Binding CloneWithConverter(Binding template, Func<Size, double> selector) => new(template.Path)
    {
        Source = template.Source,
        RelativeSource = template.RelativeSource,
        Converter = new FuncValueConverter<Size, double>(selector)
    };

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
            styleClasses = $"{styleClasses} {options.StyleClass}";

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
            CanLightDismiss = !isFullScreen && options.CanLightDismiss,
            CanDragMove = false,
            CanResize = false,
            StyleClass = styleClasses,
            TopLevelHashCode = options.HostId is null
                ? _viewContextService.CurrentTopLevel?.GetHashCode()
                : null
        };
    }

    private sealed class ModalEntry(Control view, Action? onClosed, Action<object?> complete)
    {
        public Control View { get; } = view;
        public Action? OnClosed { get; } = onClosed;
        public Action<object?> Complete { get; } = complete;
        public IDisposable? BackRegistration { get; set; }
        public Action? DetachCloseSignals { get; set; }
    }
}
