using System;
using System.Collections.Generic;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.CtuSessions;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Core.Networking;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CTUScheduler.Tests.AppServices.Services;

public class CtuSessionStoreTests
{
    private readonly FakeSecureStorage _storage = new();

    [Fact]
    public void TryRestore_WhenSessionStillValid_RestoresAllFields()
    {
        var session = CreateSession(DateTimeOffset.UtcNow.AddHours(1));
        CreateStore().Update(session);

        var restarted = CreateStore();
        var restored = restarted.TryRestore();

        restored.Should().BeTrue();
        restarted.Current.Should().BeEquivalentTo(session);
    }

    [Fact]
    public void TryRestore_WhenJwtExpired_ReturnsFalseAndDeletesStoredSession()
    {
        CreateStore().Update(CreateSession(DateTimeOffset.UtcNow.AddHours(-1)));

        var restarted = CreateStore();
        var restored = restarted.TryRestore();

        restored.Should().BeFalse();
        restarted.Current.Should().BeNull();
        _storage.Value.Should().BeNull();
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("null")]
    public void TryRestore_WhenStoredDataInvalid_ReturnsFalseAndDeletesIt(string stored)
    {
        _storage.Value = stored;

        var restored = CreateStore().TryRestore();

        restored.Should().BeFalse();
        _storage.Value.Should().BeNull();
    }

    [Fact]
    public void Cleanup_AfterLogin_DeletesStoredSession()
    {
        var store = CreateStore();
        store.Update(CreateSession(DateTimeOffset.UtcNow.AddHours(1)));

        store.Cleanup();

        _storage.Value.Should().BeNull();
    }

    [Fact]
    public void Update_WhenWriteFails_KeepsSessionInMemoryAndDropsPreviousStoredSession()
    {
        _storage.Value = "previous account";
        _storage.FailWrites = true;
        var store = CreateStore();
        var session = CreateSession(DateTimeOffset.UtcNow.AddHours(1));

        store.Update(session);

        store.Current.Should().BeSameAs(session);
        _storage.Value.Should().BeNull();
    }

    [Fact]
    public void TryRestore_WithoutSecureStorage_ReturnsFalse()
    {
        new CtuSessionStore(NullLogger<CtuSessionStore>.Instance).TryRestore().Should().BeFalse();
    }

    private CtuSessionStore CreateStore() => new(NullLogger<CtuSessionStore>.Instance, _storage);

    private static CtuSession CreateSession(DateTimeOffset expiresAt) => new(
        new DkmhSession("token", expiresAt,
            new StudentProfile("B2000001", "Nguyễn Văn Á", "DI2396A1", "KTPM", "CNTT", 49, 100, 2026, 1, 20, 8)),
        new HtqlSession(new Dictionary<string, string> { ["PHPSESSID"] = "abc" }, expiresAt));

    private sealed class FakeSecureStorage : ISecureStorage
    {
        public string? Value { get; set; }
        public bool FailWrites { get; set; }

        public string? Read() => Value;
        public void Write(string value) => Value = FailWrites ? throw new InvalidOperationException() : value;
        public void Delete() => Value = null;
    }
}
