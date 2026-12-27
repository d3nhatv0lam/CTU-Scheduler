using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;

namespace CTUScheduler.Presentation.Shared.Behaviors;

public sealed class WindowSizeClassBehavior : Behavior<Control>
{
    private IDisposable? _boundsSubscription;
    private IDisposable? _topLevelSizeSubscription;

    protected override void OnAttached()
    {
        base.OnAttached();
        if (AssociatedObject is null)
            return;

        AssociatedObject.AttachedToVisualTree += OnAttachedToVisualTree;
        AssociatedObject.DetachedFromVisualTree += OnDetachedFromVisualTree;
        if (AssociatedObject.IsAttachedToVisualTree())
            SubscribeReduceMotion();

        _boundsSubscription = AssociatedObject
            .GetObservable(Visual.BoundsProperty)
            .Subscribe(_ => UpdateClasses());

        AttachTopLevelObserver();
        ApplyPlatformClasses(isAttached: true);
        UpdateAccessibilityClasses(isAttached: true);
        UpdateClasses();
    }

    protected override void OnDetaching()
    {
        _boundsSubscription?.Dispose();
        _boundsSubscription = null;
        _topLevelSizeSubscription?.Dispose();
        _topLevelSizeSubscription = null;
        AccessibilityPreferences.ReduceMotionChanged -= OnReduceMotionChanged;

        if (AssociatedObject is not null)
        {
            AssociatedObject.AttachedToVisualTree -= OnAttachedToVisualTree;
            AssociatedObject.DetachedFromVisualTree -= OnDetachedFromVisualTree;
            ClearAllClasses(AssociatedObject);
        }

        base.OnDetaching();
    }

    private void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        SubscribeReduceMotion();
        AttachTopLevelObserver();
        ApplyPlatformClasses(isAttached: true);
        UpdateAccessibilityClasses(isAttached: true);
        UpdateClasses();
    }

    // Sự kiện static giữ cả view sống, nên chỉ đăng ký khi control còn trong visual tree
    private void SubscribeReduceMotion()
    {
        AccessibilityPreferences.ReduceMotionChanged -= OnReduceMotionChanged;
        AccessibilityPreferences.ReduceMotionChanged += OnReduceMotionChanged;
    }

    private void OnReduceMotionChanged(object? sender, EventArgs e)
    {
        UpdateAccessibilityClasses(isAttached: AssociatedObject is not null);
    }

    private void OnDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        AccessibilityPreferences.ReduceMotionChanged -= OnReduceMotionChanged;
        _topLevelSizeSubscription?.Dispose();
        _topLevelSizeSubscription = null;

        if (AssociatedObject is not null)
        {
            ClearAllClasses(AssociatedObject);
        }
    }

    private void AttachTopLevelObserver()
    {
        _topLevelSizeSubscription?.Dispose();
        _topLevelSizeSubscription = null;

        if (AssociatedObject is null)
            return;

        TopLevel? topLevel = TopLevel.GetTopLevel(AssociatedObject);
        if (topLevel is null)
            return;

        _topLevelSizeSubscription = topLevel
            .GetObservable(TopLevel.ClientSizeProperty)
            .Subscribe(_ => UpdateClasses());
    }

    private void ApplyPlatformClasses(bool isAttached)
    {
        if (AssociatedObject is null)
            return;

        AssociatedObject.Classes.Set(WindowSizeClassHelper.AndroidPlatformClass, isAttached && OperatingSystem.IsAndroid());
        AssociatedObject.Classes.Set(WindowSizeClassHelper.IosPlatformClass, isAttached && OperatingSystem.IsIOS());
    }

    private void UpdateAccessibilityClasses(bool isAttached)
    {
        if (AssociatedObject is null)
            return;

        AssociatedObject.Classes.Set(
            WindowSizeClassHelper.ReduceMotionClass,
            isAttached && AccessibilityPreferences.IsReduceMotionEnabled);
    }

    private void UpdateClasses()
    {
        if (AssociatedObject is null)
            return;

        TopLevel? topLevel = TopLevel.GetTopLevel(AssociatedObject);
        Size viewportSize = topLevel is not null && topLevel.ClientSize.Width > 0d && topLevel.ClientSize.Height > 0d
            ? topLevel.ClientSize
            : AssociatedObject.Bounds.Size;

        WindowSizeClass sizeClass = WindowSizeClassHelper.GetSizeClass(viewportSize.Width);
        WindowOrientation orientation = WindowSizeClassHelper.GetOrientation(viewportSize.Width, viewportSize.Height);

        AssociatedObject.Classes.Set(WindowSizeClassHelper.CompactClass, sizeClass == WindowSizeClass.Compact);
        AssociatedObject.Classes.Set(WindowSizeClassHelper.MediumClass, sizeClass == WindowSizeClass.Medium);
        AssociatedObject.Classes.Set(WindowSizeClassHelper.ExpandedClass, sizeClass == WindowSizeClass.Expanded);
        AssociatedObject.Classes.Set(WindowSizeClassHelper.PortraitClass, orientation == WindowOrientation.Portrait);
        AssociatedObject.Classes.Set(WindowSizeClassHelper.LandscapeClass, orientation == WindowOrientation.Landscape);
    }

    private static void ClearAllClasses(Control target)
    {
        target.Classes.Remove(WindowSizeClassHelper.CompactClass);
        target.Classes.Remove(WindowSizeClassHelper.MediumClass);
        target.Classes.Remove(WindowSizeClassHelper.ExpandedClass);
        target.Classes.Remove(WindowSizeClassHelper.PortraitClass);
        target.Classes.Remove(WindowSizeClassHelper.LandscapeClass);
        target.Classes.Remove(WindowSizeClassHelper.AndroidPlatformClass);
        target.Classes.Remove(WindowSizeClassHelper.IosPlatformClass);
        target.Classes.Remove(WindowSizeClassHelper.ReduceMotionClass);
    }
}
