using System;
using Avalonia;
using Avalonia.Interactivity;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Components;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.Scheduling.Components;

public partial class AvoidanceFilterView : ReactiveUserControl<AvoidanceFilterViewModel>
{
    private bool _hasNotifiedClose;

    public event EventHandler? ApplyRequested;

    public AvoidanceFilterView()
    {
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _hasNotifiedClose = false;
        ViewModel?.NotifyFlyoutOpened();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        NotifyClosedOnce();
        base.OnDetachedFromVisualTree(e);
    }

    private void OnApplyClick(object? sender, RoutedEventArgs e)
    {
        NotifyClosedOnce();
        ApplyRequested?.Invoke(this, EventArgs.Empty);
    }

    private void NotifyClosedOnce()
    {
        if (_hasNotifiedClose)
            return;

        _hasNotifiedClose = true;
        ViewModel?.NotifyFlyoutClosed();
    }
}
