using System.Linq;
using CTUScheduler.Presentation.Features.Contact.ViewModels;
using CTUScheduler.Presentation.Features.Grades.ViewModels;
using CTUScheduler.Presentation.Features.Home.ViewModels;
using CTUScheduler.Presentation.Features.TimetableManager.ViewModels;
using CTUScheduler.Presentation.Shells.MainShell.Models;
using FluentAssertions;
using Xunit;

namespace CTUScheduler.Tests.Presentation.Shells;

public class MainShellNavigationOptionsTests
{
    [Fact]
    public void CreateDesktopDefault_StartsWithHomeViewModelAndContainsFourPrimaryTabs()
    {
        var options = MainShellNavigationOptions.CreateDesktopDefault();

        options.Items.Should().HaveCount(4);
        options.Items.First().ViewModelType.Should().Be(typeof(HomeViewModel));
        options.Items.Select(x => x.ViewModelType).Should().Equal(
            typeof(HomeViewModel),
            typeof(TimetableManagerViewModel),
            typeof(GradesViewModel),
            typeof(ContactViewModel));
    }

    [Fact]
    public void CreateMobileDefault_StartsWithTimetableManagerViewModelAndContainsFourPrimaryTabs()
    {
        var options = MainShellNavigationOptions.CreateMobileDefault();

        options.Items.Should().HaveCount(4);
        options.Items.First().ViewModelType.Should().Be(typeof(TimetableManagerViewModel));
        options.Items.Select(x => x.ViewModelType).Should().Equal(
            typeof(TimetableManagerViewModel),
            typeof(HomeViewModel),
            typeof(GradesViewModel),
            typeof(ContactViewModel));
    }
}
