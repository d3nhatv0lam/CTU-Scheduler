using System;
using System.Collections.Generic;
using Avalonia.Data.Converters;
using CTUScheduler.Core.Models.Timetable;
using CTUScheduler.Presentation.Features.Scheduling.Models;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Components;
using Material.Icons;

namespace CTUScheduler.Mobile.UI.Views.Features.Scheduling;

public static class SchedulingConverters
{
    public static readonly IValueConverter IntIsPositive =
        new FuncValueConverter<int, bool>(static value => value > 0);

    public static readonly IValueConverter IntIsZero =
        new FuncValueConverter<int, bool>(static value => value == 0);

    public static readonly IValueConverter MissingCourses =
        new FuncValueConverter<IReadOnlyList<string>?, string>(static codes =>
            $"Chưa tải được {string.Join(", ", codes ?? [])}");

    public static readonly IValueConverter IsZeroOrLess =
        new FuncValueConverter<int, bool>(static value => value <= 0);

    public static readonly IValueConverter FormatDay =
        new FuncValueConverter<int, string>(static day => day is 1 or 8 ? "CN" : $"Thứ {day}");

    public static readonly IValueConverter PresetIcon =
        new FuncValueConverter<SchedulingPreset?, MaterialIconKind>(static preset => preset?.Name switch
        {
            "Chiến thần deadline" => MaterialIconKind.RocketLaunchOutline,
            "Chill & Cân bằng" => MaterialIconKind.ScaleBalance,
            "Cú đêm lười biếng" => MaterialIconKind.WeatherNight,
            _ => MaterialIconKind.Tune
        });

    public static readonly IValueConverter AvoidanceCellAutomation =
        new FuncValueConverter<AvoidanceCellViewModel?, string>(static cell =>
        {
            if (cell is null)
                return "Ô tránh học";

            string dayLabel = cell.Day switch
            {
                DayOfWeek.Monday => "Thứ Hai",
                DayOfWeek.Tuesday => "Thứ Ba",
                DayOfWeek.Wednesday => "Thứ Tư",
                DayOfWeek.Thursday => "Thứ Năm",
                DayOfWeek.Friday => "Thứ Sáu",
                DayOfWeek.Saturday => "Thứ Bảy",
                DayOfWeek.Sunday => "Chủ Nhật",
                _ => string.Empty
            };

            string timeLabel = cell.Time switch
            {
                TimeOfDay.Morning => "buổi Sáng",
                TimeOfDay.Afternoon => "buổi Chiều",
                TimeOfDay.Evening => "buổi Tối",
                _ => string.Empty
            };

            string stateLabel = cell.IsAvoided ? "đang tránh" : "chưa chọn";
            return $"Lịch {dayLabel} {timeLabel}, {stateLabel}";
        });
}
