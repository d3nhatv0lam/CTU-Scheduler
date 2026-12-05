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
    private static readonly IBrush DarkNavyBrush = new SolidColorBrush(Color.Parse("#051C3B"));
    private static readonly IBrush LeftAccentBrush = new SolidColorBrush(Color.Parse("#A6051C3B"));
    private static readonly IBrush SlotTrackBrush = new SolidColorBrush(Color.Parse("#33051C3B"));
    private static readonly IBrush DangerSlotBrush = new SolidColorBrush(Color.Parse("#DC2626"));
    private static readonly IBrush CancelledOverlayBrush = new SolidColorBrush(Color.Parse("#55000000"));
    private const double TotalUnits = 9.45d; // 5 morning + 0.45 mid-day break + 4 afternoon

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
        Height = 190d;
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
        if (change.Property != CellsProperty)
            return;

        SubscribeCollection(change.GetNewValue<IEnumerable<ScheduleCellUi>?>());
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        Rect bounds = new(Bounds.Size);
        if (bounds.Width <= 8d || bounds.Height <= 8d)
            return;

        IEnumerable<ScheduleCellUi>? cells = Cells;
        int dayCount = ResolveDayCount(cells);
        var layout = StripLayout.Create(bounds, dayCount);
        var brushes = new StripBrushes(
            ResolveBrush("SurfaceSecondaryBrush", Brushes.LightGray),
            ResolveBrush("DividerHairlineBrush", Brushes.Gray),
            ResolveBrush("SubTextColor", Brushes.DarkGray));

        DrawGridChrome(context, layout, brushes);

        bool hasAnyCell = false;
        if (cells is not null)
        {
            foreach (ScheduleCellUi cell in cells)
            {
                hasAnyCell = true;
                DrawCellBlock(context, cell, layout);
            }
        }

        if (!hasAnyCell)
            DrawEmptyMessage(context, layout, brushes.SubText);
    }

    private void OnThemeChanged(object? sender, EventArgs e) => InvalidateVisual();
    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => InvalidateVisual();

    // shortcut: relies on CollectionChanged when immutable CourseSection records replace cells; subscribe Shared.PropertyChanged if LiveCourseAdapter updates in-place
    private void SubscribeCollection(IEnumerable<ScheduleCellUi>? cells)
    {
        UnsubscribeCollection();
        if (cells is not INotifyCollectionChanged notify)
            return;

        _subscribedCollection = notify;
        _subscribedCollection.CollectionChanged += OnCollectionChanged;
    }

    private void UnsubscribeCollection()
    {
        if (_subscribedCollection is null)
            return;

        _subscribedCollection.CollectionChanged -= OnCollectionChanged;
        _subscribedCollection = null;
    }

    private static int ResolveDayCount(IEnumerable<ScheduleCellUi>? cells)
    {
        if (cells is null)
            return 6;

        foreach (ScheduleCellUi cell in cells)
        {
            if (MapDayColumn(cell.AttendingDay) == 6)
                return 7;
        }

        return 6;
    }

    private static void DrawGridChrome(DrawingContext context, StripLayout layout, StripBrushes brushes)
    {
        context.DrawRectangle(brushes.Surface, null, new RoundedRect(layout.Bounds, 10d));

        var dividerPen = new Pen(brushes.Divider, 0.75d);
        var faintPen = new Pen(brushes.Divider, 0.45d);
        var headerTypeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold);

        DrawDayHeaders(context, layout, brushes.SubText, dividerPen, headerTypeface);
        DrawPeriodLabelsAndLines(context, layout, brushes.SubText, dividerPen, faintPen);
    }

    private static void DrawDayHeaders(
        DrawingContext context,
        StripLayout layout,
        IBrush textBrush,
        Pen dividerPen,
        Typeface typeface)
    {
        double gridTop = layout.HeaderHeight;
        context.DrawLine(dividerPen, new Point(4d, gridTop), new Point(layout.Bounds.Width - 4d, gridTop));

        for (int i = 0; i < layout.DayCount; i++)
        {
            double x = layout.GridLeft + i * layout.ColWidth;
            context.DrawLine(dividerPen, new Point(x, 4d), new Point(x, layout.Bounds.Height - 4d));

            FormattedText ft = CreateFormattedText(DayLabels[i], typeface, 9.5d, textBrush);
            double tx = x + (layout.ColWidth - ft.Width) * 0.5d;
            double ty = (layout.HeaderHeight - ft.Height) * 0.5d;
            context.DrawText(ft, new Point(tx, ty));
        }
    }

    private static void DrawPeriodLabelsAndLines(
        DrawingContext context,
        StripLayout layout,
        IBrush textBrush,
        Pen dividerPen,
        Pen faintPen)
    {
        var periodTypeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Medium);

        for (int period = 1; period <= 9; period++)
        {
            double unitStart = period <= 5 ? period - 1d : (period - 1d) + 0.45d;
            double yTop = layout.GridTop + (unitStart / TotalUnits) * layout.GridHeight;
            double rowHeight = layout.GridHeight / TotalUnits;

            FormattedText ft = CreateFormattedText(period.ToString(CultureInfo.InvariantCulture), periodTypeface, 8.5d, textBrush);
            double tx = 4d + (layout.PeriodColWidth - 4d - ft.Width) * 0.5d;
            double ty = yTop + (rowHeight - ft.Height) * 0.5d;
            context.DrawText(ft, new Point(tx, ty));

            if (period < 5 || period > 5)
            {
                double lineY = yTop + rowHeight;
                if (lineY < layout.Bounds.Height - 5d)
                    context.DrawLine(faintPen, new Point(layout.GridLeft, lineY), new Point(layout.GridRight, lineY));
            }
        }

        double lunchTop = layout.GridTop + (5d / TotalUnits) * layout.GridHeight;
        double lunchBottom = layout.GridTop + (5.45d / TotalUnits) * layout.GridHeight;
        context.DrawLine(dividerPen, new Point(4d, lunchTop), new Point(layout.GridRight, lunchTop));
        context.DrawLine(dividerPen, new Point(4d, lunchBottom), new Point(layout.GridRight, lunchBottom));
    }

    private static void DrawCellBlock(DrawingContext context, ScheduleCellUi cell, StripLayout layout)
    {
        int dayCol = MapDayColumn(cell.AttendingDay);
        if (dayCol < 0 || dayCol >= layout.DayCount)
            return;

        Rect cellRect = ComputeCellRect(cell, dayCol, layout);
        IBrush fillBrush = cell.Shared.BackgroundColor ?? Brushes.LightSteelBlue;

        context.DrawRectangle(fillBrush, null, new RoundedRect(cellRect, 4d));
        context.DrawRectangle(LeftAccentBrush, null, new RoundedRect(new Rect(cellRect.X, cellRect.Y, 2.2d, cellRect.Height), 1.5d));

        if (cell.Shared.IsCancelled)
            context.DrawRectangle(CancelledOverlayBrush, null, new RoundedRect(cellRect, 4d));

        DrawCellContent(context, cell, cellRect);
    }

    private static Rect ComputeCellRect(ScheduleCellUi cell, int dayCol, StripLayout layout)
    {
        int startPeriod = Math.Clamp(cell.StartPeriod, 1, 9);
        int span = Math.Max(1, cell.NumberOfPeriods);

        double startUnit = startPeriod <= 5 ? startPeriod - 1d : (startPeriod - 1d) + 0.45d;
        double endUnit = Math.Min(TotalUnits, startUnit + span);
        if (startPeriod <= 5 && startPeriod + span - 1 >= 6)
            endUnit = Math.Min(TotalUnits, endUnit + 0.45d);

        double x = layout.GridLeft + dayCol * layout.ColWidth + 1.5d;
        double w = Math.Max(8d, layout.ColWidth - 3d);
        double y = layout.GridTop + (startUnit / TotalUnits) * layout.GridHeight + 1d;
        double h = Math.Max(8d, ((endUnit - startUnit) / TotalUnits) * layout.GridHeight - 2d);
        return new Rect(x, y, w, h);
    }

    private static void DrawCellContent(DrawingContext context, ScheduleCellUi cell, Rect rect)
    {
        double innerLeft = rect.X + 4d;
        double innerWidth = Math.Max(4d, rect.Width - 6d);
        double footerReserve = DrawCellSlotsBar(context, cell, rect, innerLeft, innerWidth);
        double textAreaHeight = Math.Max(0d, rect.Height - 4d - footerReserve);
        if (textAreaHeight < 9d || innerWidth < 12d)
            return;

        string headerText = string.IsNullOrWhiteSpace(cell.Shared.Group)
            ? cell.Shared.CourseCode
            : $"{cell.Shared.CourseCode} ({cell.Shared.Group.Trim()})";
        var boldTypeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold);
        FormattedText codeText = CreateFormattedText(headerText, boldTypeface, 8.2d, DarkNavyBrush);
        codeText.MaxTextWidth = innerWidth;
        codeText.MaxTextHeight = textAreaHeight;
        codeText.Trimming = TextTrimming.CharacterEllipsis;
        context.DrawText(codeText, new Point(innerLeft, rect.Y + 2.5d));

        double remainingHeight = textAreaHeight - codeText.Height - 1d;
        if (remainingHeight < 9d || string.IsNullOrWhiteSpace(cell.Shared.CourseName_VN))
            return;

        var bodyTypeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Medium);
        FormattedText nameText = CreateFormattedText(cell.Shared.CourseName_VN, bodyTypeface, 7.6d, DarkNavyBrush);
        nameText.MaxTextWidth = innerWidth;
        nameText.MaxTextHeight = remainingHeight;
        nameText.Trimming = TextTrimming.CharacterEllipsis;
        context.DrawText(nameText, new Point(innerLeft, rect.Y + 2.5d + codeText.Height + 0.5d));
    }

    private static double DrawCellSlotsBar(
        DrawingContext context,
        ScheduleCellUi cell,
        Rect rect,
        double innerLeft,
        double innerWidth)
    {
        bool isLowOrFull = cell.Shared.RemainingStudents <= 0 || cell.Shared.IsLowStatus;
        IBrush statusBrush = isLowOrFull ? DangerSlotBrush : DarkNavyBrush;

        const double barHeight = 2.5d;
        double barY = rect.Bottom - 2.5d - barHeight;
        context.DrawRectangle(SlotTrackBrush, null, new RoundedRect(new Rect(innerLeft, barY, innerWidth, barHeight), 1.25d));

        double ratio = cell.Shared.TotalStudents > 0
            ? Math.Clamp((double)cell.Shared.RemainingStudents / cell.Shared.TotalStudents, 0d, 1d)
            : 0d;
        if (ratio > 0d)
        {
            context.DrawRectangle(statusBrush, null, new RoundedRect(new Rect(innerLeft, barY, innerWidth * ratio, barHeight), 1.25d));
        }

        double reserve = barHeight + 3.5d;
        if (rect.Height >= 28d && innerWidth >= 18d)
        {
            var slotTypeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold);
            string slotLabel = cell.Shared.IsCancelled ? "XÓA" : cell.Shared.RemainingConcatTotalStudents;
            IBrush labelBrush = cell.Shared.IsCancelled || isLowOrFull ? DangerSlotBrush : DarkNavyBrush;
            FormattedText slotText = CreateFormattedText(slotLabel, slotTypeface, 7.3d, labelBrush);
            slotText.MaxTextWidth = innerWidth;
            slotText.Trimming = TextTrimming.CharacterEllipsis;
            double textY = barY - slotText.Height - 1d;
            context.DrawText(slotText, new Point(innerLeft, textY));
            reserve += slotText.Height + 1.5d;
        }

        return reserve;
    }

    private static void DrawEmptyMessage(DrawingContext context, StripLayout layout, IBrush textBrush)
    {
        FormattedText emptyText = CreateFormattedText("Chưa có tiết cố định", new Typeface(FontFamily.Default), 11d, textBrush);
        context.DrawText(emptyText, new Point(
            layout.GridLeft + (layout.GridWidth - emptyText.Width) * 0.5d,
            layout.GridTop + (layout.GridHeight - emptyText.Height) * 0.5d));
    }

    private static FormattedText CreateFormattedText(string text, Typeface typeface, double fontSize, IBrush brush) =>
        new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, fontSize, brush);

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

    private IBrush ResolveBrush(string key, IBrush fallback) =>
        this.TryFindResource(key, ActualThemeVariant, out object? resource) && resource is IBrush brush
            ? brush
            : fallback;

    private readonly record struct StripBrushes(IBrush Surface, IBrush Divider, IBrush SubText);

    private readonly record struct StripLayout(
        Rect Bounds,
        int DayCount,
        double PeriodColWidth,
        double HeaderHeight,
        double GridLeft,
        double GridRight,
        double GridTop,
        double GridWidth,
        double GridHeight,
        double ColWidth)
    {
        public static StripLayout Create(Rect bounds, int dayCount)
        {
            const double periodColWidth = 20d;
            const double headerHeight = 18d;
            const double paddingRight = 5d;
            const double paddingBottom = 5d;
            double gridLeft = periodColWidth;
            double gridRight = bounds.Width - paddingRight;
            double gridWidth = Math.Max(1d, gridRight - gridLeft);
            double gridHeight = Math.Max(1d, bounds.Height - headerHeight - paddingBottom);
            return new StripLayout(bounds, dayCount, periodColWidth, headerHeight, gridLeft, gridRight, headerHeight, gridWidth, gridHeight, gridWidth / dayCount);
        }
    }
}
