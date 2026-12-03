using CTUScheduler.Presentation.Features.Pagination.Interfaces;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.Pagination;

public partial class PaginationView : ReactiveUserControl<IPaginationInteraction>
{
    public PaginationView()
    {
        InitializeComponent();
    }
}
