using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using CTUScheduler.Presentation.Shared.Behaviors;
using FluentAssertions;
using Xunit;

namespace CTUScheduler.Tests.Presentation.Shared.Behaviors;

public class WindowSizeClassBehaviorTests
{
    [Fact]
    public void ReduceMotionChanged_IsObservedOnlyWhileControlIsInVisualTree()
    {
        var control = new Border();
        var behavior = new WindowSizeClassBehavior();
        var original = AccessibilityPreferences.IsReduceMotionEnabled;

        try
        {
            AccessibilityPreferences.IsReduceMotionEnabled = false;
            behavior.Attach(control);

            RaiseVisualTreeEvent(control, nameof(Visual.AttachedToVisualTree));
            AccessibilityPreferences.IsReduceMotionEnabled = true;
            control.Classes.Should().Contain(WindowSizeClassHelper.ReduceMotionClass);

            // Sự kiện static còn giữ behavior thì control đã gỡ vẫn bị cập nhật và không được thu hồi
            RaiseVisualTreeEvent(control, nameof(Visual.DetachedFromVisualTree));
            AccessibilityPreferences.IsReduceMotionEnabled = false;
            AccessibilityPreferences.IsReduceMotionEnabled = true;
            control.Classes.Should().NotContain(WindowSizeClassHelper.ReduceMotionClass);

            RaiseVisualTreeEvent(control, nameof(Visual.AttachedToVisualTree));
            control.Classes.Should().Contain(WindowSizeClassHelper.ReduceMotionClass);
            AccessibilityPreferences.IsReduceMotionEnabled = false;
            control.Classes.Should().NotContain(WindowSizeClassHelper.ReduceMotionClass);
        }
        finally
        {
            behavior.Detach();
            AccessibilityPreferences.IsReduceMotionEnabled = original;
        }
    }

    // Phát thẳng sự kiện để không phải thêm Avalonia.Headless chỉ cho một test
    private static void RaiseVisualTreeEvent(Visual visual, string eventName)
    {
        var field = typeof(Visual).GetField(eventName, BindingFlags.Instance | BindingFlags.NonPublic);
        field.Should().NotBeNull();
        var handler = (EventHandler<VisualTreeAttachmentEventArgs>?)field!.GetValue(visual);
        handler.Should().NotBeNull();
        handler!.Invoke(visual, null!);
    }
}
