using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.Presentation.Shells.AppShell.ViewModels;

namespace CTUScheduler.Mobile.UI.Views.Shells.AppShell;

public partial class SingleView : UserControl
{
    private readonly IAppBootstrapService? _bootstrapService;
    private bool _bootstrapStarted;

    public SingleView()
    {
        InitializeComponent();
    }

    public SingleView(MainViewModel mainViewModel, IAppBootstrapService bootstrapService) : this()
    {
        ArgumentNullException.ThrowIfNull(mainViewModel);
        ArgumentNullException.ThrowIfNull(bootstrapService);

        DataContext = mainViewModel;
        _bootstrapService = bootstrapService;
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        if (_bootstrapStarted || _bootstrapService is null)
            return;

        _bootstrapStarted = true;
        _ = InitializeBootstrapAsync();
    }

    private async Task InitializeBootstrapAsync()
    {
        try
        {
            await _bootstrapService!.InitializeAsync();
        }
        catch
        {
            // Phase 3 will surface bootstrap progress and retry state in SingleView
        }
    }
}
