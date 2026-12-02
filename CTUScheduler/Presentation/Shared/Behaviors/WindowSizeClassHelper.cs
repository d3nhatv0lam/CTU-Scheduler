namespace CTUScheduler.Presentation.Shared.Behaviors;

public enum WindowSizeClass
{
    Compact,
    Medium,
    Expanded
}

public enum WindowOrientation
{
    Portrait,
    Landscape
}

public static class WindowSizeClassHelper
{
    public const double MediumBreakpoint = 600d;
    public const double ExpandedBreakpoint = 840d;

    public const string CompactClass = "compact";
    public const string MediumClass = "medium";
    public const string ExpandedClass = "expanded";
    public const string PortraitClass = "portrait";
    public const string LandscapeClass = "landscape";
    public const string AndroidPlatformClass = "platform-android";
    public const string IosPlatformClass = "platform-ios";
    public const string ReduceMotionClass = "reduce-motion";

    public static WindowSizeClass GetSizeClass(double width)
    {
        if (double.IsNaN(width) || double.IsInfinity(width) || width < MediumBreakpoint)
            return WindowSizeClass.Compact;

        return width < ExpandedBreakpoint
            ? WindowSizeClass.Medium
            : WindowSizeClass.Expanded;
    }

    public static string GetSizeClassName(double width) => GetSizeClass(width) switch
    {
        WindowSizeClass.Compact => CompactClass,
        WindowSizeClass.Medium => MediumClass,
        WindowSizeClass.Expanded => ExpandedClass,
        _ => CompactClass
    };

    public static WindowOrientation GetOrientation(double width, double height)
    {
        if (double.IsNaN(width) || double.IsNaN(height) ||
            double.IsInfinity(width) || double.IsInfinity(height) ||
            width <= 0d || height <= 0d)
        {
            return WindowOrientation.Portrait;
        }

        return width > height
            ? WindowOrientation.Landscape
            : WindowOrientation.Portrait;
    }

    public static string GetOrientationClassName(double width, double height) =>
        GetOrientation(width, height) == WindowOrientation.Landscape
            ? LandscapeClass
            : PortraitClass;
}
