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

    public SelectableCourseSection(CourseSection courseSection, bool isSelected = false): base(courseSection, isSelected)
    {

    }
}
