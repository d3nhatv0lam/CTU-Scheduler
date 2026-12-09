using System;
using System.Collections.Generic;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Core.Networking;
using FluentAssertions;
using Xunit;

namespace CTUScheduler.Tests.Core.Networking;

public class CtuSessionTests
{
    private static StudentProfile CreateProfile() => new(
        Mssv: "B2100001",
        Name: "Nguyen Van A",
        ClassCode: "DI2196A1",
        MajorName: "Software Engineering",
        DepartmentName: "CICT",
        Cohort: 47,
        AccumulatedCredits: 90,
        CurrentAcademicYear: 2025,
        CurrentSemester: 2,
        MaxCreditsMainSemester: 20,
        MaxCreditsSummerSemester: 12);

    [Theory]
    [InlineData("", "[EMPTY]")]
    [InlineData("abc", "[REDACTED]")]
    [InlineData("12345678", "[REDACTED]")]
    [InlineData("1234567890abcdef", "12345678...[REDACTED]")]
    public void DkmhSession_ToString_RedactsAccessTokenSafely(string token, string expectedMarker)
    {
        var session = new DkmhSession(token, DateTimeOffset.UtcNow.AddHours(1), CreateProfile());

        var text = session.ToString();

        text.Should().Contain(expectedMarker);
        if (token.Length > 8)
        {
            text.Should().NotContain(token);
        }
    }

    [Fact]
    public void HtqlSession_ToString_RedactsCookieValues()
    {
        var cookies = new Dictionary<string, string>
        {
            ["PHPSESSID"] = "super-secret-cookie-value"
        };
        var session = new HtqlSession(cookies, DateTimeOffset.UtcNow.AddHours(1));

        var text = session.ToString();

        text.Should().Contain("PHPSESSID=[REDACTED]");
        text.Should().NotContain("super-secret-cookie-value");
    }

    [Fact]
    public void CtuSession_ToString_HandlesShortTokenAndContainsNoStrayInterpolationPrefix()
    {
        var session = new CtuSession(
            new DkmhSession("short", DateTimeOffset.UtcNow.AddHours(1), CreateProfile()),
            null);

        var text = session.ToString();

        text.Should().NotContain("$\"");
        text.Should().Contain("AccessToken = [REDACTED]");
        text.Should().Contain("Htql = null");
    }
}
