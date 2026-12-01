using CTUScheduler.Infrastructure.Services.Update;
using FluentAssertions;
using Xunit;

namespace CTUScheduler.Tests.Infrastructure.Services.Update;

public class AssemblyVersionUpdateServiceTests
{
    [Fact]
    public void IsInstalled_ShouldBeFalse()
    {
        var service = new AssemblyVersionUpdateService();

        service.IsInstalled.Should().BeFalse();
    }

    [Fact]
    public void CurrentVersion_ShouldNotBeNullOrWhiteSpace()
    {
        var service = new AssemblyVersionUpdateService();

        service.CurrentVersion.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task CheckForUpdatesAsync_ShouldReturnNoUpdateWithCurrentVersion()
    {
        var service = new AssemblyVersionUpdateService();

        var result = await service.CheckForUpdatesAsync();

        result.IsUpdateAvailable.Should().BeFalse();
        result.CurrentVersion.Should().Be(service.CurrentVersion);
    }
}
