using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Components;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Desktop.UI.Views.Features.Scheduling.Steps;

public partial class TimetableSchedulerView : ReactiveUserControl<TimetableSchedulerViewModel>
{
    public TimetableSchedulerView()
    {
        InitializeComponent();
    }

    private void OnReplacementSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is Control { DataContext: SchedulingCourseViewModel course } &&
            e.AddedItems is [SchedulingCourseViewModel replacement])
        {
            course.SelectedReplacement = replacement;
        }
    }

    private void OnEditNoResultsCourseClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel?.NoResultsCourse is not { } course ||
            CoursesList.ContainerFromItem(course) is not { } container ||
            container.GetVisualDescendants().OfType<Expander>().FirstOrDefault() is not { } expander)
        {
            return;
        }

        expander.IsExpanded = true;
        expander.BringIntoView();
    }
}
