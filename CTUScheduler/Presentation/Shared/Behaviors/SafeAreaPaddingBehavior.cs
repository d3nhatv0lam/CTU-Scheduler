using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Xaml.Interactivity;

namespace CTUScheduler.Presentation.Shared.Behaviors;

public sealed class SafeAreaPaddingBehavior : Behavior<Control>
{
    public static readonly StyledProperty<bool> ApplyTopProperty =
        AvaloniaProperty.Register<SafeAreaPaddingBehavior, bool>(nameof(ApplyTop), true);

    public static readonly StyledProperty<bool> ApplyBottomProperty =
        AvaloniaProperty.Register<SafeAreaPaddingBehavior, bool>(nameof(ApplyBottom), true);

    public static readonly StyledProperty<bool> ApplyLeftProperty =
        AvaloniaProperty.Register<SafeAreaPaddingBehavior, bool>(nameof(ApplyLeft), true);

    public static readonly StyledProperty<bool> ApplyRightProperty =
        AvaloniaProperty.Register<SafeAreaPaddingBehavior, bool>(nameof(ApplyRight), true);

    public static readonly StyledProperty<bool> UseMarginProperty =
        AvaloniaProperty.Register<SafeAreaPaddingBehavior, bool>(nameof(UseMargin), false);

    private IInsetsManager? _insetsManager;
    private Thickness _lastAppliedDelta;

    public bool ApplyTop
    {
        get => GetValue(ApplyTopProperty);
        set => SetValue(ApplyTopProperty, value);
    }

    public bool ApplyBottom
    {
        get => GetValue(ApplyBottomProperty);
        set => SetValue(ApplyBottomProperty, value);
    }

    public bool ApplyLeft
    {
        get => GetValue(ApplyLeftProperty);
        set => SetValue(ApplyLeftProperty, value);
    }

    public bool ApplyRight
    {
        get => GetValue(ApplyRightProperty);
        set => SetValue(ApplyRightProperty, value);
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
            UpdateInsets();
            return;
        }

        if (change.Property == ApplyTopProperty ||
            change.Property == ApplyBottomProperty ||
            change.Property == ApplyLeftProperty ||
            change.Property == ApplyRightProperty)
        {
            UpdateInsets();
        }
    }

    protected override void OnAttached()
    {
        base.OnAttached();
        if (AssociatedObject is null)
            return;

        AssociatedObject.AttachedToVisualTree += OnAttachedToVisualTree;
        AssociatedObject.DetachedFromVisualTree += OnDetachedFromVisualTree;
        AttachInsetsManager();
    }

    protected override void OnDetaching()
    {
        DetachInsetsManager();

        if (AssociatedObject is not null)
        {
            AssociatedObject.AttachedToVisualTree -= OnAttachedToVisualTree;
            AssociatedObject.DetachedFromVisualTree -= OnDetachedFromVisualTree;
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
        AttachInsetsManager();
    }

    private void OnDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        DetachInsetsManager();

        if (AssociatedObject is not null)
        {
            _lastAppliedDelta = InsetPaddingHelper.ApplyDelta(
                AssociatedObject,
                UseMargin,
                _lastAppliedDelta,
                default);
        }
    }

    private void AttachInsetsManager()
    {
        if (AssociatedObject is null)
            return;

        IInsetsManager? manager = TopLevel.GetTopLevel(AssociatedObject)?.InsetsManager;
        if (ReferenceEquals(_insetsManager, manager))
        {
            UpdateInsets();
            return;
        }

        DetachInsetsManager();
        _insetsManager = manager;
        if (_insetsManager is not null)
        {
            _insetsManager.SafeAreaChanged += OnSafeAreaChanged;
        }

        UpdateInsets();
    }

    private void DetachInsetsManager()
    {
        if (_insetsManager is null)
            return;

        _insetsManager.SafeAreaChanged -= OnSafeAreaChanged;
        _insetsManager = null;
    }

    private void OnSafeAreaChanged(object? sender, SafeAreaChangedArgs e)
    {
        ApplySafeArea(e.SafeAreaPadding);
    }

    private void UpdateInsets()
    {
        Thickness safeArea = _insetsManager?.SafeAreaPadding ?? default;
        ApplySafeArea(safeArea);
    }

    private void ApplySafeArea(Thickness safeArea)
    {
        if (AssociatedObject is null)
            return;

        Thickness nextDelta = new(
            ApplyLeft ? Math.Max(0d, safeArea.Left) : 0d,
            ApplyTop ? Math.Max(0d, safeArea.Top) : 0d,
            ApplyRight ? Math.Max(0d, safeArea.Right) : 0d,
            ApplyBottom ? Math.Max(0d, safeArea.Bottom) : 0d);

        _lastAppliedDelta = InsetPaddingHelper.ApplyDelta(
            AssociatedObject,
            UseMargin,
            _lastAppliedDelta,
            nextDelta);
    }
}
