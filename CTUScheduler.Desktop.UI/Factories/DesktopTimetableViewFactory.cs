using System;
using Avalonia.Controls;
using CTUScheduler.Desktop.UI.Views.Features.TimetableRefactor;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;
using CTUScheduler.Presentation.Services.Factories;

namespace CTUScheduler.Desktop.UI.Factories;

public sealed class DesktopTimetableViewFactory : ITimetableViewFactory
{
    public Control CreateTimetableView(TimetableViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        return new TimetableView
        {
            DataContext = viewModel
        };
    }
}
