using System;
using Avalonia.Data.Converters;
using CTUScheduler.Presentation.Features.TimetableRefactor.Models;

namespace CTUScheduler.Mobile.UI.Views.Features.TimetableRefactor;

public static class TimetableDisplayConverters
{
    private static readonly (string Start, string End)[] PeriodClockSlots =
    [
        ("07:00", "07:50"),
        ("07:50", "08:40"),
        ("08:50", "09:40"),
        ("09:50", "10:40"),
        ("10:40", "11:30"),
        ("13:30", "14:20"),
        ("14:20", "15:10"),
        ("15:20", "16:10"),
        ("16:10", "17:00")
    ];

    public static FuncValueConverter<int, bool> CountGreaterThanZero { get; } =
        new(count => count > 0);

    public static FuncValueConverter<int, bool> CountIsZero { get; } =
        new(count => count == 0);

    public static FuncValueConverter<ScheduleCellUi?, string> FormatPeriodRange { get; } =
        new(cell =>
        {
            if (cell is null)
                return string.Empty;

            int start = cell.StartPeriod;
            int end = start + Math.Max(1, cell.NumberOfPeriods) - 1;
            return start == end ? $"Tiết {start}" : $"Tiết {start}–{end}";
        });

    public static FuncValueConverter<ScheduleCellUi?, string> FormatTimeRange { get; } =
        new(cell =>
        {
            if (cell is null)
                return string.Empty;

            int start = cell.StartPeriod;
            int end = start + Math.Max(1, cell.NumberOfPeriods) - 1;
            if (start >= 1 && end <= PeriodClockSlots.Length && start <= end)
            {
                return $"{PeriodClockSlots[start - 1].Start} – {PeriodClockSlots[end - 1].End}";
            }

            return start > PeriodClockSlots.Length ? "Buổi tối" : string.Empty;
        });

    public static FuncValueConverter<ScheduleCellUi?, string> FormatSessionLabel { get; } =
        new(cell =>
        {
            if (cell is null)
                return string.Empty;

            if (cell.StartPeriod <= 5)
                return "Sáng";
            if (cell.StartPeriod <= 9)
                return "Chiều";
            return "Tối";
        });

    public static FuncValueConverter<int, string> FormatDayCellCount { get; } =
        new(count => count switch
        {
            <= 0 => "Không có buổi học",
            1 => "1 buổi học",
            _ => $"{count} buổi học"
        });
}
