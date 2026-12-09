using System;
using System.IO;
using System.Threading.Tasks;
using CTUScheduler.Core.Models.Settings;
using CTUScheduler.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace CTUScheduler.Tests.Infrastructure.Repositories;

public sealed class UserPreferencesRepositoryTests : IDisposable
{
    private readonly string _tempRoot;

    public UserPreferencesRepositoryTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"ctu-scheduler-prefs-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Fact]
    public async Task LoadAsync_WhenTargetMissingAndLegacyExists_MigratesAndLoadsLegacyPreferences()
    {
        var legacyPath = Path.Combine(_tempRoot, "RxAmethyst", "CTUScheduler", "UserPreferences.json");
        var targetPath = Path.Combine(_tempRoot, "ctu-scheduler", "UserPreferences.json");

        var legacyRepo = CreateRepository(legacyPath, legacyFilePath: null);
        var savedPrefs = new UserPreferences
        {
            Appearance = new AppearanceSettings { Theme = AppTheme.Dark },
            Auth = new AuthSettings { IsSaveUsername = true, SavedUserName = "B2100001" }
        };
        (await legacyRepo.SaveAsync(savedPrefs)).IsSuccess.Should().BeTrue();

        var repo = CreateRepository(targetPath, legacyPath);

        var result = await repo.LoadAsync();

        result.IsSuccess.Should().BeTrue();
        File.Exists(targetPath).Should().BeTrue();
        result.Content!.Appearance.Theme.Should().Be(AppTheme.Dark);
        result.Content.Auth.IsSaveUsername.Should().BeTrue();
        result.Content.Auth.SavedUserName.Should().Be("B2100001");
    }

    [Fact]
    public async Task LoadAsync_WhenTargetAlreadyExists_DoesNotOverwriteWithLegacy()
    {
        var legacyPath = Path.Combine(_tempRoot, "RxAmethyst", "CTUScheduler", "UserPreferences.json");
        var targetPath = Path.Combine(_tempRoot, "ctu-scheduler", "UserPreferences.json");

        var legacyRepo = CreateRepository(legacyPath, legacyFilePath: null);
        await legacyRepo.SaveAsync(new UserPreferences
        {
            Appearance = new AppearanceSettings { Theme = AppTheme.Dark }
        });

        var targetRepo = CreateRepository(targetPath, legacyPath);
        await targetRepo.SaveAsync(new UserPreferences
        {
            Appearance = new AppearanceSettings { Theme = AppTheme.Light }
        });

        var result = await targetRepo.LoadAsync();

        result.IsSuccess.Should().BeTrue();
        result.Content!.Appearance.Theme.Should().Be(AppTheme.Light);
    }

    [Fact]
    public async Task LoadAsync_WhenNeitherTargetNorLegacyExists_ReturnsDefaultPreferences()
    {
        var legacyPath = Path.Combine(_tempRoot, "RxAmethyst", "CTUScheduler", "UserPreferences.json");
        var targetPath = Path.Combine(_tempRoot, "ctu-scheduler", "UserPreferences.json");
        var repo = CreateRepository(targetPath, legacyPath);

        var result = await repo.LoadAsync();

        result.IsSuccess.Should().BeTrue();
        result.Content.Should().Be(new UserPreferences());
        File.Exists(targetPath).Should().BeFalse();
    }

    private static UserPreferencesRepository CreateRepository(string filePath, string? legacyFilePath)
    {
        var options = Options.Create(new UserPreferencesOptions
        {
            FilePath = filePath,
            LegacyFilePath = legacyFilePath
        });
        return new UserPreferencesRepository(options, NullLogger<UserPreferencesRepository>.Instance);
    }
}
