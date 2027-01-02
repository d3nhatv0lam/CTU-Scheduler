using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Metadata;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Shared.Behaviors;
using CTUScheduler.Presentation.Shared.Models.Identifiers;
using Irihi.Avalonia.Shared.Contracts;
using Material.Icons;
using Material.Icons.Avalonia;
using Ursa.Common;
using Ursa.Controls;
using Ursa.Controls.Options;

namespace CTUScheduler.Mobile.UI.Controls;

public enum AdaptiveSheetDesktopMode
{
    CenteredDialog,
    SideDrawer
}

public class AdaptiveSheet : Control
{
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<AdaptiveSheet, bool>(
            nameof(IsOpen),
            false,
            defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<AdaptiveSheet, string?>(nameof(Title));

    public static readonly StyledProperty<object?> SheetContentProperty =
        AvaloniaProperty.Register<AdaptiveSheet, object?>(nameof(SheetContent));

    public static readonly StyledProperty<IDataTemplate?> ContentTemplateProperty =
        AvaloniaProperty.Register<AdaptiveSheet, IDataTemplate?>(nameof(ContentTemplate));

    public static readonly StyledProperty<object?> SheetDataContextProperty =
        AvaloniaProperty.Register<AdaptiveSheet, object?>(nameof(SheetDataContext));

    public static readonly StyledProperty<bool> CanLightDismissProperty =
        AvaloniaProperty.Register<AdaptiveSheet, bool>(nameof(CanLightDismiss), true);

    public static readonly StyledProperty<bool> ShowDragHandleProperty =
        AvaloniaProperty.Register<AdaptiveSheet, bool>(nameof(ShowDragHandle), true);

    public static readonly StyledProperty<bool> ShowCloseButtonProperty =
        AvaloniaProperty.Register<AdaptiveSheet, bool>(nameof(ShowCloseButton), true);

    public static readonly StyledProperty<string?> HostIdProperty =
        AvaloniaProperty.Register<AdaptiveSheet, string?>(nameof(HostId), DialogIds.Root);

    public static readonly StyledProperty<AdaptiveSheetDesktopMode> DesktopModeProperty =
        AvaloniaProperty.Register<AdaptiveSheet, AdaptiveSheetDesktopMode>(
            nameof(DesktopMode),
            AdaptiveSheetDesktopMode.CenteredDialog);

    public static readonly StyledProperty<double> MaxContentWidthProperty =
        AvaloniaProperty.Register<AdaptiveSheet, double>(nameof(MaxContentWidth), 520d);

    public static readonly StyledProperty<IBackNavigationCoordinator?> BackNavigationCoordinatorProperty =
        AvaloniaProperty.Register<AdaptiveSheet, IBackNavigationCoordinator?>(
            nameof(BackNavigationCoordinator),
            inherits: true);

    private SheetDialogContext? _activeContext;
    private Task? _activePresentationTask;
    private bool _isPresenting;
    private bool _isUpdatingIsOpen;

    public event EventHandler? Opened;
    public event EventHandler? Closed;

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    [Content]
    public object? SheetContent
    {
        get => GetValue(SheetContentProperty);
        set => SetValue(SheetContentProperty, value);
    }

    public IDataTemplate? ContentTemplate
    {
        get => GetValue(ContentTemplateProperty);
        set => SetValue(ContentTemplateProperty, value);
    }

    public object? SheetDataContext
    {
        get => GetValue(SheetDataContextProperty);
        set => SetValue(SheetDataContextProperty, value);
    }

    public bool CanLightDismiss
    {
        get => GetValue(CanLightDismissProperty);
        set => SetValue(CanLightDismissProperty, value);
    }

    public bool ShowDragHandle
    {
        get => GetValue(ShowDragHandleProperty);
        set => SetValue(ShowDragHandleProperty, value);
    }

    public bool ShowCloseButton
    {
        get => GetValue(ShowCloseButtonProperty);
        set => SetValue(ShowCloseButtonProperty, value);
    }

    public string? HostId
    {
        get => GetValue(HostIdProperty);
        set => SetValue(HostIdProperty, value);
    }

    public AdaptiveSheetDesktopMode DesktopMode
    {
        get => GetValue(DesktopModeProperty);
        set => SetValue(DesktopModeProperty, value);
    }

    public double MaxContentWidth
    {
        get => GetValue(MaxContentWidthProperty);
        set => SetValue(MaxContentWidthProperty, value);
    }

    public IBackNavigationCoordinator? BackNavigationCoordinator
    {
        get => GetValue(BackNavigationCoordinatorProperty);
        set => SetValue(BackNavigationCoordinatorProperty, value);
    }

    public AdaptiveSheet()
    {
        IsVisible = false;
        IsHitTestVisible = false;
    }

    public void Open() => SetCurrentValue(IsOpenProperty, true);

    public void Close()
    {
        _activeContext?.Close();
        SetIsOpenSafely(false);
    }

    public async Task CloseAsync()
    {
        Task? pending = _activePresentationTask;
        Close();
        if (pending is not null)
        {
            try
            {
                await pending;
            }
            catch
            {
                // Ignore cancellation/cleanup faults while closing the sheet.
            }
        }
    }

    public static async Task ShowContentAsync(
        Control anchorControl,
        object? content,
        string? title = null,
        object? dataContext = null,
        IDataTemplate? contentTemplate = null,
        bool canLightDismiss = true,
        bool showDragHandle = true,
        bool showCloseButton = true,
        string? hostId = null,
        AdaptiveSheetDesktopMode desktopMode = AdaptiveSheetDesktopMode.CenteredDialog,
        double maxContentWidth = 520d,
        IBackNavigationCoordinator? backNavigationCoordinator = null)
    {
        ArgumentNullException.ThrowIfNull(anchorControl);

        TopLevel? topLevel = TopLevel.GetTopLevel(anchorControl);
        IBackNavigationCoordinator? coordinator = backNavigationCoordinator
            ?? anchorControl.GetValue(BackNavigationCoordinatorProperty);

        await PresentSheetCoreAsync(
            topLevel,
            content,
            contentTemplate,
            dataContext ?? anchorControl.DataContext,
            title,
            canLightDismiss,
            showDragHandle,
            showCloseButton,
            hostId ?? DialogIds.Root,
            desktopMode,
            maxContentWidth,
            coordinator,
            context => { });
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (IsOpen && !_isPresenting)
        {
            _ = PresentAsync();
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _activeContext?.Close();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property != IsOpenProperty || _isUpdatingIsOpen)
            return;

        bool isOpen = change.GetNewValue<bool>();
        if (isOpen)
        {
            if (!_isPresenting && TopLevel.GetTopLevel(this) is not null)
            {
                _ = PresentAsync();
            }
        }
        else
        {
            _activeContext?.Close();
        }
    }

    private async Task PresentAsync()
    {
        if (_isPresenting)
            return;

        TopLevel? topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null)
            return;

        _isPresenting = true;
        Opened?.Invoke(this, EventArgs.Empty);

        Task presentationTask = PresentSheetCoreAsync(
            topLevel,
            SheetContent,
            ContentTemplate,
            SheetDataContext ?? DataContext,
            Title,
            CanLightDismiss,
            ShowDragHandle,
            ShowCloseButton,
            HostId,
            DesktopMode,
            MaxContentWidth,
            BackNavigationCoordinator,
            context => _activeContext = context);

        _activePresentationTask = presentationTask;

        try
        {
            await presentationTask;
        }
        finally
        {
            _activePresentationTask = null;
            _activeContext = null;
            _isPresenting = false;
            SetIsOpenSafely(false);
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void SetIsOpenSafely(bool value)
    {
        if (IsOpen == value)
            return;

        _isUpdatingIsOpen = true;
        try
        {
            SetCurrentValue(IsOpenProperty, value);
        }
        finally
        {
            _isUpdatingIsOpen = false;
        }
    }

    private static async Task PresentSheetCoreAsync(
        TopLevel? topLevel,
        object? content,
        IDataTemplate? contentTemplate,
        object? dataContext,
        string? title,
        bool canLightDismiss,
        bool showDragHandle,
        bool showCloseButton,
        string? hostId,
        AdaptiveSheetDesktopMode desktopMode,
        double maxContentWidth,
        IBackNavigationCoordinator? backNavigationCoordinator,
        Action<SheetDialogContext> onContextCreated)
    {
        double width = topLevel?.ClientSize.Width > 0d ? topLevel.ClientSize.Width : 412d;
        double height = topLevel?.ClientSize.Height > 0d ? topLevel.ClientSize.Height : 840d;
        WindowSizeClass sizeClass = WindowSizeClassHelper.GetSizeClass(width);
        bool isCompact = sizeClass == WindowSizeClass.Compact;

        var dialogContext = new SheetDialogContext();
        onContextCreated(dialogContext);

        IDisposable? backRegistration = backNavigationCoordinator?.RegisterHandler(300, () =>
        {
            dialogContext.Close();
            return true;
        });

        ContentPresenter bodyPresenter = new()
        {
            Content = content,
            ContentTemplate = contentTemplate
        };

        Border sheetSurface = BuildSheetSurface(
            bodyPresenter,
            dataContext,
            title,
            isCompact,
            showDragHandle,
            showCloseButton,
            maxContentWidth,
            height,
            dialogContext);

        try
        {
            int? topLevelHash = string.IsNullOrEmpty(hostId) ? topLevel?.GetHashCode() : null;

            if (isCompact)
            {
                var drawerOptions = new DrawerOptions
                {
                    Position = Position.Bottom,
                    CanLightDismiss = canLightDismiss,
                    IsCloseButtonVisible = false,
                    CanResize = false,
                    StyleClass = "adaptive-sheet",
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    TopLevelHashCode = topLevelHash
                };

                await OverlayDrawer.ShowCustomAsync<object?>(sheetSurface, dialogContext, hostId, drawerOptions);
            }
            else if (desktopMode == AdaptiveSheetDesktopMode.SideDrawer)
            {
                var drawerOptions = new DrawerOptions
                {
                    Position = Position.Right,
                    CanLightDismiss = canLightDismiss,
                    IsCloseButtonVisible = false,
                    CanResize = false,
                    MinWidth = 360d,
                    MaxWidth = maxContentWidth,
                    StyleClass = "adaptive-sheet",
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    TopLevelHashCode = topLevelHash
                };

                await OverlayDrawer.ShowCustomAsync<object?>(sheetSurface, dialogContext, hostId, drawerOptions);
            }
            else
            {
                var dialogOptions = new OverlayDialogOptions
                {
                    Title = string.Empty,
                    CanLightDismiss = canLightDismiss,
                    IsCloseButtonVisible = false,
                    CanDragMove = false,
                    CanResize = false,
                    Buttons = DialogButton.None,
                    StyleClass = "adaptive-sheet",
                    HorizontalAnchor = HorizontalPosition.Center,
                    VerticalAnchor = VerticalPosition.Center,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    TopLevelHashCode = topLevelHash
                };

                await OverlayDialog.ShowCustomAsync<object?>(sheetSurface, dialogContext, hostId, dialogOptions);
            }
        }
        finally
        {
            backRegistration?.Dispose();
            // Detach content so declarative controls inside AdaptiveSheet can be reopened without parent conflicts.
            bodyPresenter.Content = null;
        }
    }

    private static Border BuildSheetSurface(
        ContentPresenter bodyPresenter,
        object? dataContext,
        string? title,
        bool isCompact,
        bool showDragHandle,
        bool showCloseButton,
        double maxContentWidth,
        double viewportHeight,
        SheetDialogContext dialogContext)
    {
        var surface = new Border
        {
            MaxHeight = Math.Max(320d, viewportHeight * 0.88d),
            HorizontalAlignment = isCompact ? HorizontalAlignment.Stretch : HorizontalAlignment.Center,
            ClipToBounds = true
        };

        surface.Classes.Add("adaptive-sheet-surface");
        surface.Classes.Add(isCompact ? WindowSizeClassHelper.CompactClass : WindowSizeClassHelper.ExpandedClass);
        if (OperatingSystem.IsAndroid())
            surface.Classes.Add(WindowSizeClassHelper.AndroidPlatformClass);
        if (OperatingSystem.IsIOS())
            surface.Classes.Add(WindowSizeClassHelper.IosPlatformClass);

        if (isCompact)
        {
            surface.Padding = new Thickness(0, 0, 0, 12);
            surface.AttachedToVisualTree += OnCompactSurfaceAttached;
            Interaction.GetBehaviors(surface).Add(new SafeAreaPaddingBehavior
            {
                ApplyTop = false,
                ApplyBottom = true,
                ApplyLeft = true,
                ApplyRight = true
            });
        }
        else
        {
            surface.MinWidth = 360d;
            surface.MaxWidth = maxContentWidth;
        }

        var layoutGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto, Auto, *"),
            DataContext = dataContext
        };

        if (isCompact && showDragHandle)
        {
            Button handleButton = BuildDragHandle(dialogContext);
            Grid.SetRow(handleButton, 0);
            layoutGrid.Children.Add(handleButton);
        }

        if (!string.IsNullOrWhiteSpace(title) || showCloseButton)
        {
            Grid headerGrid = BuildHeader(title, showCloseButton, dialogContext);
            Grid.SetRow(headerGrid, 1);
            layoutGrid.Children.Add(headerGrid);
        }

        var bodyScroller = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = bodyPresenter
        };
        Grid.SetRow(bodyScroller, 2);
        layoutGrid.Children.Add(bodyScroller);

        surface.Child = layoutGrid;
        return surface;
    }

    // Ursa chỉ đặt vị trí lúc mở, nội dung dài ra sau đó sẽ tràn khỏi mép dưới màn hình
    private static void OnCompactSurfaceAttached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if ((sender as Visual)?.FindAncestorOfType<CustomDrawerControl>() is not { } drawer)
            return;

        drawer.SizeChanged += (_, args) =>
        {
            if (args.PreviousSize.Height > 0d && drawer.GetVisualParent() is { } host)
                Canvas.SetTop(drawer, Math.Max(0d, host.Bounds.Height - args.NewSize.Height));
        };
    }

    private static Button BuildDragHandle(SheetDialogContext dialogContext)
    {
        var pill = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        pill.Classes.Add("adaptive-sheet-handle-pill");

        var handleButton = new Button
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0, 10, 0, 6),
            Content = pill
        };
        handleButton.Classes.Add("adaptive-sheet-handle");
        handleButton.Classes.Add("adaptive-sheet-handle-btn");
        AutomationProperties.SetName(handleButton, "Đóng bảng tùy chọn");

        double? dragStartY = null;
        handleButton.PointerPressed += (_, args) =>
        {
            dragStartY = args.GetPosition(handleButton).Y;
        };
        handleButton.PointerMoved += (_, args) =>
        {
            if (!dragStartY.HasValue)
                return;

            double deltaY = args.GetPosition(handleButton).Y - dragStartY.Value;
            if (deltaY >= 44d)
            {
                dragStartY = null;
                dialogContext.Close();
            }
        };
        handleButton.PointerReleased += (_, _) => dragStartY = null;
        handleButton.PointerCaptureLost += (_, _) => dragStartY = null;
        handleButton.Click += (_, _) => dialogContext.Close();

        return handleButton;
    }

    private static Grid BuildHeader(string? title, bool showCloseButton, SheetDialogContext dialogContext)
    {
        var headerGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*, Auto"),
            Margin = new Thickness(20, 4, 12, 8)
        };

        if (!string.IsNullOrWhiteSpace(title))
        {
            var titleBlock = new TextBlock
            {
                Text = title,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            };
            titleBlock.Classes.Add("adaptive-sheet-title");
            Grid.SetColumn(titleBlock, 0);
            headerGrid.Children.Add(titleBlock);
        }

        if (showCloseButton)
        {
            var closeButton = new Button
            {
                VerticalAlignment = VerticalAlignment.Center,
                Content = new MaterialIcon
                {
                    Kind = MaterialIconKind.Close,
                    Width = 20,
                    Height = 20
                }
            };
            closeButton.Classes.Add("touch-icon-btn");
            AutomationProperties.SetName(closeButton, "Đóng");
            closeButton.Click += (_, _) => dialogContext.Close();

            Grid.SetColumn(closeButton, 1);
            headerGrid.Children.Add(closeButton);
        }

        return headerGrid;
    }

    private sealed class SheetDialogContext : IDialogContext
    {
        private EventHandler<object?>? _requestClose;

        public event EventHandler<object?>? RequestClose
        {
            add => _requestClose += value;
            remove => _requestClose -= value;
        }

        public void Close() => _requestClose?.Invoke(this, null);
    }
}
