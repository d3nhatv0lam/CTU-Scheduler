using CTUScheduler.Presentation.Shared.Behaviors;
using FluentAssertions;
using Xunit;

namespace CTUScheduler.Tests.Presentation.Shared.Behaviors;

public class WindowSizeClassHelperTests
{
    [Theory]
    [InlineData(0d, WindowSizeClass.Compact, WindowSizeClassHelper.CompactClass)]
    [InlineData(360d, WindowSizeClass.Compact, WindowSizeClassHelper.CompactClass)]
    [InlineData(599d, WindowSizeClass.Compact, WindowSizeClassHelper.CompactClass)]
    [InlineData(599.999d, WindowSizeClass.Compact, WindowSizeClassHelper.CompactClass)]
    [InlineData(600d, WindowSizeClass.Medium, WindowSizeClassHelper.MediumClass)]
    [InlineData(720d, WindowSizeClass.Medium, WindowSizeClassHelper.MediumClass)]
    [InlineData(839d, WindowSizeClass.Medium, WindowSizeClassHelper.MediumClass)]
    [InlineData(839.999d, WindowSizeClass.Medium, WindowSizeClassHelper.MediumClass)]
    [InlineData(840d, WindowSizeClass.Expanded, WindowSizeClassHelper.ExpandedClass)]
    [InlineData(1280d, WindowSizeClass.Expanded, WindowSizeClassHelper.ExpandedClass)]
    public void GetSizeClass_MapsExactBreakpoints(
        double width,
        WindowSizeClass expectedSizeClass,
        string expectedClassName)
    {
        WindowSizeClass actual = WindowSizeClassHelper.GetSizeClass(width);
        string actualName = WindowSizeClassHelper.GetSizeClassName(width);

        actual.Should().Be(expectedSizeClass);
        actualName.Should().Be(expectedClassName);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(-100d)]
    public void GetSizeClass_InvalidWidths_FallsBackToCompact(double width)
    {
        WindowSizeClass actual = WindowSizeClassHelper.GetSizeClass(width);

        actual.Should().Be(WindowSizeClass.Compact);
        WindowSizeClassHelper.GetSizeClassName(width).Should().Be(WindowSizeClassHelper.CompactClass);
    }

    [Theory]
    [InlineData(412d, 915d, WindowOrientation.Portrait, WindowSizeClassHelper.PortraitClass)]
    [InlineData(600d, 600d, WindowOrientation.Portrait, WindowSizeClassHelper.PortraitClass)]
    [InlineData(915d, 412d, WindowOrientation.Landscape, WindowSizeClassHelper.LandscapeClass)]
    [InlineData(1280d, 800d, WindowOrientation.Landscape, WindowSizeClassHelper.LandscapeClass)]
    [InlineData(0d, 0d, WindowOrientation.Portrait, WindowSizeClassHelper.PortraitClass)]
    [InlineData(double.NaN, 800d, WindowOrientation.Portrait, WindowSizeClassHelper.PortraitClass)]
    public void GetOrientation_MapsPortraitAndLandscape(
        double width,
        double height,
        WindowOrientation expectedOrientation,
        string expectedClassName)
    {
        WindowOrientation actual = WindowSizeClassHelper.GetOrientation(width, height);
        string actualName = WindowSizeClassHelper.GetOrientationClassName(width, height);

        actual.Should().Be(expectedOrientation);
        actualName.Should().Be(expectedClassName);
    }
}
