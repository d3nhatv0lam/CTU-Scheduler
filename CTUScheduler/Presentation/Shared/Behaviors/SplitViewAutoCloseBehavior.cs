using System;
using System.Reactive.Disposables;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactions.Custom;

namespace CTUScheduler.Presentation.Shared.Behaviors;

/// <summary>
/// Tự động đóng SplitView khi chọn hoặc chạm vào một mục trong ListBox
/// ở chế độ hiển thị phủ (CompactOverlay / Overlay).
/// </summary>
public sealed class SplitViewAutoCloseBehavior : AttachedToVisualTreeBehavior<ListBox>
{
    public static readonly StyledProperty<SplitView?> TargetSplitViewProperty =
        AvaloniaProperty.Register<SplitViewAutoCloseBehavior, SplitView?>(nameof(TargetSplitView));

    public SplitView? TargetSplitView
    {
        get => GetValue(TargetSplitViewProperty);
        set => SetValue(TargetSplitViewProperty, value);
    }

    protected override IDisposable OnAttachedToVisualTreeOverride()
    {
        if (AssociatedObject is null)
            return Disposable.Empty;

        var listBox = AssociatedObject;
        listBox.SelectionChanged += OnSelectionChanged;
        listBox.AddHandler(InputElement.TappedEvent, OnTapped, handledEventsToo: true);

        return Disposable.Create(() =>
        {
            listBox.SelectionChanged -= OnSelectionChanged;
            listBox.RemoveHandler(InputElement.TappedEvent, OnTapped);
        });
    }

    private void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        TryAutoClose();
    }

    private void OnTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Visual source &&
            source.FindAncestorOfType<ListBoxItem>(includeSelf: true) is not null)
        {
            TryAutoClose();
        }
    }

    private void TryAutoClose()
    {
        if (TargetSplitView is { IsPaneOpen: true } splitView &&
            splitView.DisplayMode is SplitViewDisplayMode.CompactOverlay or SplitViewDisplayMode.Overlay)
        {
            splitView.IsPaneOpen = false;
        }
    }
}
