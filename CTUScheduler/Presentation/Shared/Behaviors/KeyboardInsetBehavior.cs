using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Xaml.Interactivity;

namespace CTUScheduler.Presentation.Shared.Behaviors;

public sealed class KeyboardInsetBehavior : Behavior<Control>
{
    public static readonly StyledProperty<double> ExtraBottomOffsetProperty =
        AvaloniaProperty.Register<KeyboardInsetBehavior, double>(nameof(ExtraBottomOffset), 0d);

    public static readonly StyledProperty<bool> UseMarginProperty =
        AvaloniaProperty.Register<KeyboardInsetBehavior, bool>(nameof(UseMargin), false);

    private IInputPane? _inputPane;
    private Thickness _lastAppliedDelta;

    public double ExtraBottomOffset
    {
        get => GetValue(ExtraBottomOffsetProperty);
        set => SetValue(ExtraBottomOffsetProperty, value);
    }

    public bool UseMargin
    {
        get => GetValue(UseMarginProperty);
        set => SetValue(UseMarginProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == UseMarginProperty && AssociatedObject is not null && _lastAppliedDelta != default)
        {
            bool oldUseMargin = change.GetOldValue<bool>();
            InsetPaddingHelper.ApplyDelta(AssociatedObject, oldUseMargin, _lastAppliedDelta, default);
            _lastAppliedDelta = default;
            UpdateInset();
            return;
        }

        if (change.Property == ExtraBottomOffsetProperty)
        {
            UpdateInset();
        }
    }

    protected override void OnAttached()
    {
        base.OnAttached();
        if (AssociatedObject is null)
            return;

        AssociatedObject.AttachedToVisualTree += OnAttachedToVisualTree;
        AssociatedObject.DetachedFromVisualTree += OnDetachedFromVisualTree;
        AssociatedObject.SizeChanged += OnSizeChanged;
        AttachInputPane();
    }

    protected override void OnDetaching()
    {
        DetachInputPane();

        if (AssociatedObject is not null)
        {
            AssociatedObject.AttachedToVisualTree -= OnAttachedToVisualTree;
            AssociatedObject.DetachedFromVisualTree -= OnDetachedFromVisualTree;
            AssociatedObject.SizeChanged -= OnSizeChanged;
            _lastAppliedDelta = InsetPaddingHelper.ApplyDelta(
                AssociatedObject,
                UseMargin,
                _lastAppliedDelta,
                default);
        }

        base.OnDetaching();
    }

    private void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        AttachInputPane();
    }

    private void OnDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        DetachInputPane();

        if (AssociatedObject is not null)
        {
            _lastAppliedDelta = InsetPaddingHelper.ApplyDelta(
                AssociatedObject,
                UseMargin,
                _lastAppliedDelta,
                default);
        }
    }

    private void OnSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        UpdateInset();
    }

    private void AttachInputPane()
    {
        if (AssociatedObject is null)
            return;

        IInputPane? inputPane = TopLevel.GetTopLevel(AssociatedObject)?.InputPane;
        if (ReferenceEquals(_inputPane, inputPane))
        {
            UpdateInset();
            return;
        }

        DetachInputPane();
        _inputPane = inputPane;
        if (_inputPane is not null)
        {
            _inputPane.StateChanged += OnInputPaneStateChanged;
        }

        UpdateInset();
    }

    private void DetachInputPane()
    {
        if (_inputPane is null)
            return;

        _inputPane.StateChanged -= OnInputPaneStateChanged;
        _inputPane = null;
    }

    private void OnInputPaneStateChanged(object? sender, InputPaneStateEventArgs e)
    {
        ApplyState(e.NewState, e.EndRect);
    }

    private void UpdateInset()
    {
        if (_inputPane is null)
        {
            ApplyState(InputPaneState.Closed, default);
            return;
        }

        ApplyState(_inputPane.State, _inputPane.OccludedRect);
    }

    private void ApplyState(InputPaneState state, Rect occludedRect)
    {
        if (AssociatedObject is null)
            return;

        double bottomInset = 0d;
        if (state == InputPaneState.Open && occludedRect.Height > 0d)
        {
            bottomInset = CalculateBottomOverlap(occludedRect);
            if (bottomInset > 0d)
            {
                bottomInset = Math.Max(0d, bottomInset + ExtraBottomOffset);
            }
        }

        Thickness nextDelta = new(0d, 0d, 0d, bottomInset);
        _lastAppliedDelta = InsetPaddingHelper.ApplyDelta(
            AssociatedObject,
            UseMargin,
            _lastAppliedDelta,
            nextDelta);
    }

    private double CalculateBottomOverlap(Rect occludedRect)
    {
        if (AssociatedObject is null)
            return 0d;

        TopLevel? topLevel = TopLevel.GetTopLevel(AssociatedObject);
        if (topLevel is null || occludedRect.Y <= 0d || AssociatedObject.Bounds.Height <= 0d)
            return Math.Max(0d, occludedRect.Height);

        Point? topLeft = AssociatedObject.TranslatePoint(default, topLevel);
        if (!topLeft.HasValue)
            return Math.Max(0d, occludedRect.Height);

        // Exclude padding/margin already applied by other behaviors (e.g. SafeAreaPaddingBehavior)
        // so the virtual keyboard inset never double-counts bottom system bar padding.
        double externalBottomInset = Math.Max(
            0d,
            InsetPaddingHelper.GetCurrentInsetThickness(AssociatedObject, UseMargin).Bottom - _lastAppliedDelta.Bottom);

        double contentBottom = topLeft.Value.Y + AssociatedObject.Bounds.Height - externalBottomInset;
        return Math.Clamp(contentBottom - occludedRect.Y, 0d, occludedRect.Height);
    }
}
