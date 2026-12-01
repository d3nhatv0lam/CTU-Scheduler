using Avalonia.Controls;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;

namespace CTUScheduler.Presentation.Services.Factories;

public interface ITimetableViewFactory
{
    Control CreateTimetableView(TimetableViewModel viewModel);
}
