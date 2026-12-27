using System;
using System.Collections.Generic;
using System.Reactive;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Services.CtuSessions;
using CTUScheduler.Core.Exceptions;
using CTUScheduler.Core.Interfaces;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Core.Models.Shared.Results;
using CTUScheduler.Core.Networking;
using CTUScheduler.Infrastructure.Sites.CTU.Abstractions;
using CTUScheduler.Infrastructure.Sites.CTU.Models.Auth;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace CTUScheduler.Tests.AppServices.Services;

public class SessionCoordinatorTests
{
    [Fact]
    public async Task StartSessionAsync_WhenAuthenticateThrowsCaptchaBlocked_ReturnsCaptchaRequiredFailure()
    {
        var authClient = Substitute.For<IAuthClient>();
        authClient.PingAuthServerAsync(Arg.Any<CancellationToken>())
            .Returns(AuthServerStatus.Healthy);
        authClient.AuthenticateAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns<Task<CTUScheduler.Core.Networking.CtuSession>>(_ =>
                throw new CaptchaBlockedException("Kẹt Captcha, hãy bật VPN hoặc đổi mạng"));

        var sessionStore = Substitute.For<ICtuSessionStore>();
        var heartbeatService = Substitute.For<ISessionHeartbeatService>();
        heartbeatService.SessionExpired.Returns(Observable.Never<Unit>());

        var coordinator = new SessionCoordinator(
            authClient,
            sessionStore,
            heartbeatService,
            new Lazy<IEnumerable<ICleanup>>(() => []),
            new Lazy<IEnumerable<ICleanupAsync>>(() => []),
            Substitute.For<ILogger<SessionCoordinator>>());

        var result = await coordinator.StartSessionAsync("B2000001", "secret");

        result.IsFailed.Should().BeTrue();
        result.Kind.Should().Be(OperationFailureReason.Forbidden);
        result.Errors.Should().Contain(e => e.Code == "Auth.CaptchaRequired");
    }

    [Fact]
    public async Task RefreshSessionAsync_WhenReAuthRejectedAndJwtAlive_DisablesHtqlWithoutDeadlock()
    {
        var (coordinator, store, authClient) = CreateCoordinator();
        var session = CreateSession("B2000001");
        store.Update(session);
        authClient.TrySilentReAuthAsync(Arg.Any<CtuSession>(), Arg.Any<CancellationToken>())
            .Returns((CtuSession?)null);

        // Task.Run: nếu tái diễn deadlock thì chỉ kẹt luồng nền, test vẫn báo lỗi sau timeout
        var refreshed = await Task.Run(() => coordinator.RefreshSessionAsync(session, CancellationToken.None))
            .WaitAsync(TimeSpan.FromSeconds(3));

        refreshed.Should().BeNull();
        store.Current.Should().NotBeNull();
        store.Current!.Htql.Should().BeNull();
        store.Current.Dkmh.Should().Be(session.Dkmh);
    }

    [Fact]
    public async Task RefreshSessionAsync_WhenLoggedOutDuringReAuth_DoesNotRestoreSession()
    {
        var (coordinator, store, authClient) = CreateCoordinator();
        var session = CreateSession("B2000001");
        store.Update(session);
        var reAuth = new TaskCompletionSource<CtuSession?>();
        authClient.TrySilentReAuthAsync(Arg.Any<CtuSession>(), Arg.Any<CancellationToken>())
            .Returns(reAuth.Task);

        var refreshTask = coordinator.RefreshSessionAsync(session, CancellationToken.None);
        await coordinator.EndSessionAsync();
        reAuth.SetResult(CreateSession("B2000001"));

        (await refreshTask).Should().BeNull();
        store.Current.Should().BeNull();
    }

    [Fact]
    public async Task RefreshSessionAsync_WhenAnotherUserLoggedInDuringReAuth_KeepsNewUserSession()
    {
        var (coordinator, store, authClient) = CreateCoordinator();
        var oldSession = CreateSession("B2000001");
        var newSession = CreateSession("B2000002");
        store.Update(oldSession);
        var reAuth = new TaskCompletionSource<CtuSession?>();
        authClient.TrySilentReAuthAsync(Arg.Any<CtuSession>(), Arg.Any<CancellationToken>())
            .Returns(reAuth.Task);

        var refreshTask = coordinator.RefreshSessionAsync(oldSession, CancellationToken.None);
        await coordinator.EndSessionAsync();
        store.Update(newSession);
        reAuth.SetResult(CreateSession("B2000001"));

        (await refreshTask).Should().BeNull();
        store.Current.Should().BeSameAs(newSession);
    }

    [Fact]
    public async Task RefreshSessionAsync_WhenReAuthSucceeds_StoresRefreshedSession()
    {
        var (coordinator, store, authClient) = CreateCoordinator();
        var session = CreateSession("B2000001");
        var refreshedSession = CreateSession("B2000001");
        store.Update(session);
        authClient.TrySilentReAuthAsync(Arg.Any<CtuSession>(), Arg.Any<CancellationToken>())
            .Returns(refreshedSession);

        var result = await coordinator.RefreshSessionAsync(session, CancellationToken.None);

        result.Should().BeSameAs(refreshedSession);
        store.Current.Should().BeSameAs(refreshedSession);
    }

    private static (SessionCoordinator Coordinator, CtuSessionStore Store, IAuthClient AuthClient) CreateCoordinator()
    {
        var authClient = Substitute.For<IAuthClient>();
        var heartbeatService = Substitute.For<ISessionHeartbeatService>();
        heartbeatService.SessionExpired.Returns(Observable.Never<Unit>());
        var store = new CtuSessionStore(NullLogger<CtuSessionStore>.Instance);

        var coordinator = new SessionCoordinator(
            authClient,
            store,
            heartbeatService,
            new Lazy<IEnumerable<ICleanup>>(() => [store]),
            new Lazy<IEnumerable<ICleanupAsync>>(() => []),
            NullLogger<SessionCoordinator>.Instance);

        return (coordinator, store, authClient);
    }

    private static CtuSession CreateSession(string studentId)
    {
        var expiresAt = DateTimeOffset.UtcNow.AddHours(1);
        var profile = new StudentProfile(studentId, "Test", "", "", "", 49, 0, 2026, 1, 20, 20);

        return new CtuSession(
            new DkmhSession("token", expiresAt, profile),
            new HtqlSession(new Dictionary<string, string>(), expiresAt));
    }
}
