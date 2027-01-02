using System;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Threading.Tasks;
using CTUScheduler.Presentation.Base;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Services.UserInteractionService.Extensions;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Shared.Interfaces;
using CTUScheduler.Presentation.Shared.Models.Identifiers;
using Irihi.Avalonia.Shared.Contracts;
using ReactiveUI;

namespace CTUScheduler.Presentation.Features.Scheduling.ViewModels.Shells;

public class SchedulingDialogViewModel : ViewModelBase, IScreen, IDisposable, IDialogContext
{
    private readonly CompositeDisposable _disposables = new();

    public event EventHandler<object?>? RequestClose;
    public void Close() => RequestClose?.Invoke(this, null);

    public RoutingState Router { get; } = new();
    public ReactiveCommand<Unit, Unit> CloseDialogCommand { get; }

    public SchedulingDialogViewModel(
        INavigationRegionManager navigationRegionManager,
        IUserInteractionService userInteractionService)
    {
        navigationRegionManager.Register(RegionIds.Scheduling, this)
            .DisposeWith(_disposables);

        CloseDialogCommand = ReactiveCommand.CreateFromTask(() => ConfirmAndCloseAsync(userInteractionService))
            .DisposeWith(_disposables);

        navigationRegionManager.NavigateTo<SchedulingWizardViewModel>(RegionIds.Scheduling);

        var interactionDisposable = new SerialDisposable().DisposeWith(_disposables);

        Router
            .CurrentViewModel
            .Subscribe(childVm =>
            {
                if (childVm is IHaveCloseInteraction<Unit> closeable)
                {
                    interactionDisposable.Disposable = closeable.CloseInteraction
                        .RegisterHandler(context =>
                            {
                                Close();
                                context.SetOutput(Unit.Default);
                            }
                        );
                }
                else
                {
                    interactionDisposable.Disposable = Disposable.Empty;
                }
            })
            .DisposeWith(_disposables);
    }

    private async Task ConfirmAndCloseAsync(IUserInteractionService userInteractionService)
    {
        if (Router.GetCurrentViewModel() is SchedulingWizardViewModel { HasUnsavedChanges: true } &&
            !await userInteractionService.Dialog.ConfirmAsync(
                "Đóng mà chưa lưu?",
                "Lịch đã chọn và các thay đổi về môn sẽ mất.",
                "Đóng", "Ở lại"))
        {
            return;
        }

        Close();
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}