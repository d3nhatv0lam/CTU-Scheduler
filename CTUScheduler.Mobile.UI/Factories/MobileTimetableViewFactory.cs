using System;
using Avalonia.Controls;
using CTUScheduler.Mobile.UI.Views.Features.TimetableRefactor;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;
using CTUScheduler.Presentation.Services.Factories;

namespace CTUScheduler.Mobile.UI.Factories;

public sealed class MobileTimetableViewFactory : ITimetableViewFactory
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
