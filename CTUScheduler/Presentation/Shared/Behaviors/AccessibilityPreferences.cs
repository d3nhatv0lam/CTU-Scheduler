using System;

namespace CTUScheduler.Presentation.Shared.Behaviors;

public static class AccessibilityPreferences
{
    private static bool _isReduceMotionEnabled;

    public static event EventHandler? ReduceMotionChanged;

    public static bool IsReduceMotionEnabled
    {
        get => _isReduceMotionEnabled;
        set
        {
            if (_isReduceMotionEnabled == value)
                return;

            _isReduceMotionEnabled = value;
            ReduceMotionChanged?.Invoke(null, EventArgs.Empty);
        }
    }
}
