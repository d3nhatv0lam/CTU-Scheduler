using System.Collections.Generic;
using CTUScheduler.Core.Extensions;
using FluentAssertions;
using Xunit;

namespace CTUScheduler.Tests.Core.Extensions;

public class UriExtensionsTests
{
    [Fact]
    public void AppendQueryString_EmptyOrNullParams_ReturnsOriginalUri()
    {
        const string url = "https://example.com/api";

        url.AppendQueryString(null).Should().Be(url);
        url.AppendQueryString(new Dictionary<string, string>()).Should().Be(url);
    }

    [Fact]
    public void AppendQueryString_UriWithoutQuery_AppendsWithQuestionMark()
    {
        const string url = "https://example.com/api";
        var query = new Dictionary<string, string>
        {
            ["a"] = "1",
            ["b"] = "hello world"
        };

        var result = url.AppendQueryString(query);

        result.Should().Be("https://example.com/api?a=1&b=hello+world");
    }

    [Fact]
    public void AppendQueryString_UriAlreadyHasQuery_AppendsWithAmpersand()
    {
        const string url = "https://example.com/api?existing=true";
        var query = new Dictionary<string, string>
        {
            ["page"] = "2"
        };

        var result = url.AppendQueryString(query);

        result.Should().Be("https://example.com/api?existing=true&page=2");
    }
}
