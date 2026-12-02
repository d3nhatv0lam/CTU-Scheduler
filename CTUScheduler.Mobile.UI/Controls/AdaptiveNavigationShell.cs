using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using CTUScheduler.Presentation.Shared.Behaviors;
using CTUScheduler.Presentation.Shells.MainShell.Models;

namespace CTUScheduler.Mobile.UI.Controls;

[TemplatePart("PART_SplitView", typeof(SplitView))]
[TemplatePart("PART_BottomNavList", typeof(ListBox))]
[TemplatePart("PART_SideNavList", typeof(ListBox))]
[PseudoClasses(":compact", ":medium", ":expanded", ":android", ":ios", ":has-primary-action")]
public class AdaptiveNavigationShell : ContentControl
{
    public static readonly StyledProperty<IEnumerable<NavigationItem>?> ItemsSourceProperty =
        AvaloniaProperty.Register<AdaptiveNavigationShell, IEnumerable<NavigationItem>?>(nameof(ItemsSource));

    public static readonly StyledProperty<NavigationItem?> SelectedItemProperty =
        AvaloniaProperty.Register<AdaptiveNavigationShell, NavigationItem?>(
            nameof(SelectedItem),
            defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<object?> HeaderContentProperty =
        AvaloniaProperty.Register<AdaptiveNavigationShell, object?>(nameof(HeaderContent));

    public static readonly StyledProperty<object?> FooterContentProperty =
        AvaloniaProperty.Register<AdaptiveNavigationShell, object?>(nameof(FooterContent));

    public static readonly StyledProperty<object?> ToolbarContentProperty =
        AvaloniaProperty.Register<AdaptiveNavigationShell, object?>(nameof(ToolbarContent));

    public static readonly StyledProperty<object?> PrimaryActionContentProperty =
        AvaloniaProperty.Register<AdaptiveNavigationShell, object?>(nameof(PrimaryActionContent));

    public static readonly StyledProperty<bool> IsPaneOpenProperty =
        AvaloniaProperty.Register<AdaptiveNavigationShell, bool>(
            nameof(IsPaneOpen),
            true,
            defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    private SplitView? _splitView;
    private ListBox? _bottomNavList;
    private ListBox? _sideNavList;
    private IDisposable? _topLevelSizeSubscription;
    private bool _isSyncingSelection;

    public IEnumerable<NavigationItem>? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public NavigationItem? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public object? HeaderContent
    {
        get => GetValue(HeaderContentProperty);
        set => SetValue(HeaderContentProperty, value);
    }

    public object? FooterContent
    {
        get => GetValue(FooterContentProperty);
        set => SetValue(FooterContentProperty, value);
    }

    public object? ToolbarContent
    {
        get => GetValue(ToolbarContentProperty);
        set => SetValue(ToolbarContentProperty, value);
    }

    public object? PrimaryActionContent
    {
        get => GetValue(PrimaryActionContentProperty);
        set => SetValue(PrimaryActionContentProperty, value);
    }

    public bool IsPaneOpen
    {
        get => GetValue(IsPaneOpenProperty);
        set => SetValue(IsPaneOpenProperty, value);
    }

    public AdaptiveNavigationShell()
    {
        PseudoClasses.Set(":android", OperatingSystem.IsAndroid());
        PseudoClasses.Set(":ios", OperatingSystem.IsIOS());
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        DetachTemplateParts();
        base.OnApplyTemplate(e);

        _splitView = e.NameScope.Find<SplitView>("PART_SplitView");
        _bottomNavList = e.NameScope.Find<ListBox>("PART_BottomNavList");
        _sideNavList = e.NameScope.Find<ListBox>("PART_SideNavList");

        if (_bottomNavList is not null)
        {
            _bottomNavList.SelectionChanged += OnNavListSelectionChanged;
        }

        if (_sideNavList is not null)
        {
            _sideNavList.SelectionChanged += OnNavListSelectionChanged;
        }

        UpdateSizeClassState();
        SyncListSelections();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        AttachTopLevelSizeObserver();
        UpdateSizeClassState();
        SyncListSelections();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _topLevelSizeSubscription?.Dispose();
        _topLevelSizeSubscription = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void AttachTopLevelSizeObserver()
    {
        _topLevelSizeSubscription?.Dispose();
        _topLevelSizeSubscription = null;

        TopLevel? topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null)
            return;

        _topLevelSizeSubscription = topLevel
            .GetObservable(TopLevel.ClientSizeProperty)
            .Subscribe(_ => UpdateSizeClassState());
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == BoundsProperty)
        {
            UpdateSizeClassState();
        }
        else if (change.Property == SelectedItemProperty || change.Property == ItemsSourceProperty)
        {
            SyncListSelections();
        }
        else if (change.Property == PrimaryActionContentProperty)
        {
            PseudoClasses.Set(":has-primary-action", PrimaryActionContent is not null);
        }
        else if (change.Property == IsPaneOpenProperty)
        {
            UpdateSizeClassState();
        }
    }

    private void DetachTemplateParts()
    {
        if (_bottomNavList is not null)
        {
            _bottomNavList.SelectionChanged -= OnNavListSelectionChanged;
            _bottomNavList = null;
        }

        if (_sideNavList is not null)
        {
            _sideNavList.SelectionChanged -= OnNavListSelectionChanged;
            _sideNavList = null;
        }

        _splitView = null;
    }

    private void OnNavListSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isSyncingSelection || e.AddedItems.Count == 0)
            return;

        if (e.AddedItems[0] is NavigationItem selected && !Equals(SelectedItem, selected))
        {
            SetCurrentValue(SelectedItemProperty, selected);
        }
    }

    private void SyncListSelections()
    {
        if (_isSyncingSelection)
            return;

        _isSyncingSelection = true;
        try
        {
            NavigationItem? selected = SelectedItem;
            if (_bottomNavList is not null && !Equals(_bottomNavList.SelectedItem, selected))
            {
                _bottomNavList.SelectedItem = selected;
            }

            if (_sideNavList is not null && !Equals(_sideNavList.SelectedItem, selected))
            {
                _sideNavList.SelectedItem = selected;
            }
        }
        finally
        {
            _isSyncingSelection = false;
        }
    }

    private void UpdateSizeClassState()
    {
        double topLevelWidth = TopLevel.GetTopLevel(this)?.ClientSize.Width ?? 0d;
        double width = topLevelWidth > 0d
            ? topLevelWidth
            : (Bounds.Width > 0d ? Bounds.Width : 412d);

        WindowSizeClass sizeClass = WindowSizeClassHelper.GetSizeClass(width);

        PseudoClasses.Set(":compact", sizeClass == WindowSizeClass.Compact);
        PseudoClasses.Set(":medium", sizeClass == WindowSizeClass.Medium);
        PseudoClasses.Set(":expanded", sizeClass == WindowSizeClass.Expanded);
        PseudoClasses.Set(":has-primary-action", PrimaryActionContent is not null);

        if (_splitView is null)
            return;

        switch (sizeClass)
        {
            case WindowSizeClass.Compact:
                _splitView.DisplayMode = SplitViewDisplayMode.Overlay;
                _splitView.CompactPaneLength = 0d;
                _splitView.IsPaneOpen = false;
                break;

            case WindowSizeClass.Medium:
                _splitView.DisplayMode = SplitViewDisplayMode.CompactInline;
                _splitView.CompactPaneLength = 76d;
                _splitView.OpenPaneLength = 250d;
                _splitView.IsPaneOpen = false;
                break;

            case WindowSizeClass.Expanded:
                _splitView.DisplayMode = SplitViewDisplayMode.CompactInline;
                _splitView.CompactPaneLength = 76d;
                _splitView.OpenPaneLength = 250d;
                _splitView.IsPaneOpen = IsPaneOpen;
                break;
        }
    }
}
