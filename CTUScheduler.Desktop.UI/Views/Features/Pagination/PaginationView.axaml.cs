using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using ReactiveUI.Avalonia;
using CTUScheduler.Presentation.Features.Pagination.Interfaces;
using CTUScheduler.Presentation.Features.Pagination.ViewModels;

namespace CTUScheduler.Desktop.UI.Views.Features.Pagination;

public partial class PaginationView : ReactiveUserControl<IPaginationInteraction>{
    public PaginationView()
    {
        InitializeComponent();
    }
}