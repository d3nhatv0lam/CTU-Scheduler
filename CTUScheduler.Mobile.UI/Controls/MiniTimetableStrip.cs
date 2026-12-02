using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CTUScheduler.Presentation.Features.TimetableRefactor.Models;

namespace CTUScheduler.Mobile.UI.Controls;

public sealed class MiniTimetableStrip : Control
{
    private static readonly string[] DayLabels = ["T2", "T3", "T4", "T5", "T6", "T7", "CN"];

    public static readonly StyledProperty<IEnumerable<ScheduleCellUi>?> CellsProperty =
        AvaloniaProperty.Register<MiniTimetableStrip, IEnumerable<ScheduleCellUi>?>(nameof(Cells));

    private INotifyCollectionChanged? _subscribedCollection;

    static MiniTimetableStrip()
    {
        AffectsRender<MiniTimetableStrip>(CellsProperty);
    }

    public IEnumerable<ScheduleCellUi>? Cells
    {
        get => GetValue(CellsProperty);
        set => SetValue(CellsProperty, value);
    }

    public MiniTimetableStrip()
    {
        Height = 96d;
        ClipToBounds = true;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ActualThemeVariantChanged += OnThemeChanged;
        SubscribeCollection(Cells);
        InvalidateVisual();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ActualThemeVariantChanged -= OnThemeChanged;
        UnsubscribeCollection();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == CellsProperty)
        {
            SubscribeCollection(change.GetNewValue<IEnumerable<ScheduleCellUi>?>());
            InvalidateVisual();
        }
    }

    private void OnThemeChanged(object? sender, EventArgs e) => InvalidateVisual();

    private void SubscribeCollection(IEnumerable<ScheduleCellUi>? cells)
    {
        UnsubscribeCollection();
        if (cells is INotifyCollectionChanged notify)
        {
            _subscribedCollection = notify;
            _subscribedCollection.CollectionChanged += OnCollectionChanged;
        }
    }

    private void UnsubscribeCollection()
    {
        if (_subscribedCollection is null)
            return;

        _subscribedCollection.CollectionChanged -= OnCollectionChanged;
        _subscribedCollection = null;
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => InvalidateVisual();

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        Rect bounds = new(Bounds.Size);
        if (bounds.Width <= 4d || bounds.Height <= 4d)
            return;

        IBrush surfaceBrush = ResolveBrush("SurfaceSecondaryBrush", Brushes.LightGray);
        IBrush dividerBrush = ResolveBrush("DividerHairlineBrush", Brushes.Gray);
        IBrush subTextBrush = ResolveBrush("SubTextColor", Brushes.DarkGray);

        context.DrawRectangle(surfaceBrush, null, new RoundedRect(bounds, 10d));

        const double paddingX = 6d;
        const double headerHeight = 18d;
        const double paddingBottom = 6d;
        double gridWidth = Math.Max(1d, bounds.Width - paddingX * 2d);
        double gridHeight = Math.Max(1d, bounds.Height - headerHeight - paddingBottom);
        double colWidth = gridWidth / 7d;

        var headerTypeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold);
        var dividerPen = new Pen(dividerBrush, 0.75d);

        // Day headers & subtle vertical dividers
        for (int i = 0; i < 7; i++)
        {
            double x = paddingX + i * colWidth;
            if (i > 0)
            {
                context.DrawLine(
                    dividerPen,
                    new Point(x, 4d),
                    new Point(x, bounds.Height - 4d));
            }

            var ft = new FormattedText(
                DayLabels[i],
                CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight,
                headerTypeface,
                10d,
                subTextBrush);

            double tx = x + (colWidth - ft.Width) * 0.5d;
            double ty = (headerHeight - ft.Height) * 0.5d + 1d;
            context.DrawText(ft, new Point(tx, ty));
        }

        // Subtle mid-day line (between period 5 and 6)
        double midY = headerHeight + gridHeight * (5d / 9.5d);
        context.DrawLine(
            dividerPen,
            new Point(paddingX, midY),
            new Point(bounds.Width - paddingX, midY));

        IEnumerable<ScheduleCellUi>? cells = Cells;
        if (cells is null)
            return;

        bool hasAnyCell = false;
        const double totalUnits = 9.5d; // 5 morning + 0.5 gap + 4 afternoon
        const double cellInsetX = 2.5d;

        foreach (ScheduleCellUi cell in cells)
        {
            hasAnyCell = true;
            int dayCol = MapDayColumn(cell.AttendingDay);
            if (dayCol < 0 || dayCol > 6)
                continue;

            int startPeriod = Math.Clamp(cell.StartPeriod, 1, 9);
            int span = Math.Max(1, cell.NumberOfPeriods);

            double startUnit = startPeriod <= 5
                ? startPeriod - 1
                : (startPeriod - 1) + 0.5d;
            double endUnit = Math.Min(totalUnits, startUnit + span);
            if (startPeriod <= 5 && startPeriod + span - 1 >= 6)
            {
                endUnit = Math.Min(totalUnits, endUnit + 0.5d);
            }

            double x = paddingX + dayCol * colWidth + cellInsetX;
            double w = Math.Max(4d, colWidth - cellInsetX * 2d);
            double y = headerHeight + (startUnit / totalUnits) * gridHeight + 1d;
            double h = Math.Max(5d, ((endUnit - startUnit) / totalUnits) * gridHeight - 2d);

            IBrush fillBrush = cell.Shared.BackgroundColor ?? Brushes.LightSteelBlue;
            context.DrawRectangle(fillBrush, null, new RoundedRect(new Rect(x, y, w, h), 3.5d));
        }

        if (!hasAnyCell)
        {
            var emptyText = new FormattedText(
                "Chưa có tiết cố định",
                CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight,
                new Typeface(FontFamily.Default),
                11d,
                subTextBrush);

            context.DrawText(
                emptyText,
                new Point(
                    (bounds.Width - emptyText.Width) * 0.5d,
                    headerHeight + (gridHeight - emptyText.Height) * 0.5d));
        }
    }

    private static int MapDayColumn(int attendingDay) => attendingDay switch
    {
        2 => 0,
        3 => 1,
        4 => 2,
        5 => 3,
        6 => 4,
        7 => 5,
        8 or 1 => 6,
        _ => -1
    };

    private IBrush ResolveBrush(string key, IBrush fallback)
    {
        if (this.TryFindResource(key, ActualThemeVariant, out object? resource) && resource is IBrush brush)
            return brush;

        return fallback;
    }
}
