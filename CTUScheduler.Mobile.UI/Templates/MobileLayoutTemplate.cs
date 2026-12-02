using Avalonia.Controls;
using Avalonia.Controls.Templates;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;

namespace CTUScheduler.Mobile.UI.Templates;

public sealed class MobileLayoutTemplate : IDataTemplate
{
    public bool Match(object? data) => data is TimetableLayoutBaseViewModel;

    public Control? Build(object? param) => new TextBlock
    {
        Text = (param as TimetableLayoutBaseViewModel)?.Name ?? "Thời khóa biểu"
    };
}
