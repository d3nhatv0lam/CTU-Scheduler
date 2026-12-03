using System.Reactive.Disposables.Fluent;
using ReactiveUI.Avalonia;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using ReactiveUI;

namespace CTUScheduler.Desktop.UI.Views.Features.Scheduling.Steps;

public partial class FindCourseView : ReactiveUserControl<FindCourseViewModel>
{
    public FindCourseView()
    {
        InitializeComponent();
        this.WhenActivated(disposables =>
        {
        });
    }
}