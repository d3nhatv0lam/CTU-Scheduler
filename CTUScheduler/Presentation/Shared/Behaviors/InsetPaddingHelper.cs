using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace CTUScheduler.Presentation.Shared.Behaviors;

internal static class InsetPaddingHelper
{
    public static Thickness ApplyDelta(
        Control target,
        bool preferMargin,
        Thickness previousDelta,
        Thickness nextDelta)
    {
        if (previousDelta == nextDelta)
            return previousDelta;

        if (!preferMargin)
        {
            switch (target)
            {
                case Decorator decorator:
                    decorator.Padding = AdjustThickness(decorator.Padding, previousDelta, nextDelta);
                    return nextDelta;
                case TemplatedControl templatedControl:
                    templatedControl.Padding = AdjustThickness(templatedControl.Padding, previousDelta, nextDelta);
                    return nextDelta;
                case TextBlock textBlock:
                    textBlock.Padding = AdjustThickness(textBlock.Padding, previousDelta, nextDelta);
                    return nextDelta;
            }
        }

        target.Margin = AdjustThickness(target.Margin, previousDelta, nextDelta);
        return nextDelta;
    }

    public static Thickness GetCurrentInsetThickness(Control target, bool preferMargin)
    {
        if (!preferMargin)
        {
            switch (target)
            {
                case Decorator decorator:
                    return decorator.Padding;
                case TemplatedControl templatedControl:
                    return templatedControl.Padding;
                case TextBlock textBlock:
                    return textBlock.Padding;
            }
        }

        return target.Margin;
    }

    private static Thickness AdjustThickness(Thickness current, Thickness previousDelta, Thickness nextDelta)
    {
        double left = Math.Max(0d, current.Left - previousDelta.Left + nextDelta.Left);
        double top = Math.Max(0d, current.Top - previousDelta.Top + nextDelta.Top);
        double right = Math.Max(0d, current.Right - previousDelta.Right + nextDelta.Right);
        double bottom = Math.Max(0d, current.Bottom - previousDelta.Bottom + nextDelta.Bottom);
        return new Thickness(left, top, right, bottom);
    }
}
