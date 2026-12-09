using System;
using System.Collections.Generic;
using System.Web;

namespace CTUScheduler.Core.Extensions;

public static class UriExtensions
{
    public static string AppendQueryString(this string uri, IReadOnlyDictionary<string, string>? queryParams)
    {
        ArgumentNullException.ThrowIfNull(uri);

        if (queryParams is null || queryParams.Count == 0)
        {
            return uri;
        }

        var query = HttpUtility.ParseQueryString(string.Empty);
        foreach (var kvp in queryParams)
        {
            query[kvp.Key] = kvp.Value;
        }

        var queryString = query.ToString();
        if (string.IsNullOrEmpty(queryString))
        {
            return uri;
        }

        if (uri.EndsWith('?') || uri.EndsWith('&'))
        {
            return $"{uri}{queryString}";
        }

        var separator = uri.Contains('?') ? '&' : '?';
        return $"{uri}{separator}{queryString}";
    }
}