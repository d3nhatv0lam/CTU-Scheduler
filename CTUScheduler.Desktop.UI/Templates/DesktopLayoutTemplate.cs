using Avalonia.Controls;
using Avalonia.Controls.Templates;
using CTUScheduler.Desktop.UI.Views.Features.TimetableRefactor;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;

namespace CTUScheduler.Desktop.UI.Templates;

public class DesktopLayoutTemplate : IDataTemplate
{
    public bool Match(object? data)
    {
        return data is TimetableLayoutBaseViewModel;
    }

    public Control? Build(object? param)
    {
        return new TimetableLayoutView();
    }
}
