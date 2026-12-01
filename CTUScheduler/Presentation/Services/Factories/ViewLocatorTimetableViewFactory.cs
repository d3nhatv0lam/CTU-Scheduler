using System;
using Avalonia.Controls;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;
using ReactiveUI;

namespace CTUScheduler.Presentation.Services.Factories;

public sealed class ViewLocatorTimetableViewFactory : ITimetableViewFactory
{
    private readonly IViewLocator _viewLocator;

    public ViewLocatorTimetableViewFactory(IViewLocator viewLocator)
    {
        _viewLocator = viewLocator;
    }

    public Control CreateTimetableView(TimetableViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        if (_viewLocator.ResolveView(viewModel) is not Control control)
        {
            throw new InvalidOperationException($"No view registered for {nameof(TimetableViewModel)}.");
        }

        control.DataContext = viewModel;
        return control;
    }
}
