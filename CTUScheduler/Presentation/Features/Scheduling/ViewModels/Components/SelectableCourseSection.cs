using System.Linq;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Presentation.Shared.Interfaces;
using CTUScheduler.Presentation.Shared.Models;
using ReactiveUI;

namespace CTUScheduler.Presentation.Features.Scheduling.ViewModels.Components;

public class SelectableCourseSection : SelectableItem<CourseSection>, IEnabled
{
    private bool _isEnabled = true;

    public bool IsEnabled
    {
        get => _isEnabled;
        set => this.RaiseAndSetIfChanged(ref _isEnabled, value);
    }

    public bool IsFull => Item.RemainingStudents <= 0;

    public string SeatsText => IsFull ? "Hết chỗ" : $"Còn {Item.RemainingStudents}/{Item.TotalStudents}";

    public string ScheduleText => Item.ClassDays.Count == 0
        ? "Chưa có giờ học"
        : string.Join(", ", Item.ClassDays.Select(x =>
            $"{(x.AttendingDay is 1 or 8 ? "CN" : $"T{x.AttendingDay}")} tiết {x.StartPeriod}-{x.EndPeriod}"));

    public SelectableCourseSection(CourseSection courseSection, bool isSelected = false): base(courseSection, isSelected)
    {

    }
}
