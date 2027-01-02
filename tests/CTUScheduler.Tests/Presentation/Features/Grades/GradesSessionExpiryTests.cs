using System;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.CtuSessions;
using CTUScheduler.AppServices.Services.UserSessionService;
using CTUScheduler.Core.Models.Academic.Grades;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Core.Models.Shared.Results;
using CTUScheduler.Core.Networking;
using CTUScheduler.Presentation.Features.Authentication.ViewModels;
using CTUScheduler.Presentation.Features.Grades.ViewModels;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Services.Theme;
using CTUScheduler.Presentation.Services.UserInteractionService.Interfaces;
using CTUScheduler.Presentation.Services.UserInteractionService.Models.Dialogs;
using CTUScheduler.Presentation.Shared.Dialogs.ViewModels;
using CTUScheduler.Presentation.Shared.Models.Identifiers;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using ReactiveUI;
using Xunit;
using static CTUScheduler.Tests.ReactiveUiTestSetup;

namespace CTUScheduler.Tests.Presentation.Features.Grades;

public class GradesSessionExpiryTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    [Theory]
    [InlineData(1, true, true)]
    [InlineData(1, false, false)]
    [InlineData(-1, false, true)]
    public async Task Sync_WhenPhpSessionExpired_LeavesPageOnlyIfJwtExpiredOrUserAccepts(
        int jwtHoursLeft, bool userAccepts, bool expectsLogin)
    {
        var gradeService = Substitute.For<IGradeService>();
        gradeService.RefreshGradesAsync(Arg.Any<CancellationToken>()).Returns(
            OperationResult.Failed("expired", "Grades.Unauthorized", OperationFailureReason.Unauthorized));
        var gradeStore = Substitute.For<IGradeStore>();
        gradeStore.Current.Returns((GradeTranscript?)null);
        gradeStore.Changed.Returns(Observable.Return<GradeTranscript?>(null));
        var session = Substitute.For<ICtuSessionAccessor>();
        session.Current.Returns(new CtuSession(
            new DkmhSession("token", DateTimeOffset.UtcNow.AddHours(jwtHoursLeft),
                new StudentProfile("B2000001", "Test", "", "", "", 49, 0, 2026, 1, 20, 20)), null));
        var connectivity = Substitute.For<IConnectivityService>();
        connectivity.IsInternetAvailable.Returns(Observable.Return(true));

        var prompted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var interaction = Substitute.For<IUserInteractionService>();
        interaction.Dialog.ShowModal<ConfirmDialogViewModel, bool>(default!, default).ReturnsForAnyArgs(_ =>
        {
            prompted.TrySetResult();
            return Task.FromResult(userAccepts);
        });

        var loginShown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var root = Substitute.For<ICachingNavigationService>();
        root.NavigateAndResetTo(typeof(LoginViewModel), Arg.Any<object?>()).Returns(_ =>
        {
            loginShown.TrySetResult();
            return Task.CompletedTask;
        });
        var navigation = Substitute.For<INavigationRegionManager>();
        navigation.Get(RegionIds.Root).Returns(root);

        using var vm = OnUi(() => new GradesViewModel(Substitute.For<IScreen>(), gradeService, gradeStore, session,
            Substitute.For<IThemeService>(), interaction, navigation, connectivity,
            NullLogger<GradesViewModel>.Instance));
        using var activation = OnUi(() => vm.Activator.Activate());

        if (jwtHoursLeft > 0) await prompted.Task.WaitAsync(Timeout);
        if (expectsLogin) await loginShown.Task.WaitAsync(Timeout);
        else await root.DidNotReceiveWithAnyArgs().NavigateAndResetTo(default!);
    }
}
