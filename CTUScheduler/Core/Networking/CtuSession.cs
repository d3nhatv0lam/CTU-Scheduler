using System;
using System.Collections.Generic;
using System.Linq;
using CTUScheduler.Core.Models.Shared;

namespace CTUScheduler.Core.Networking;

public record DkmhSession(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    StudentProfile Profile
)
{
    public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresAt;

    public override string ToString()
    {
        var redactedToken = string.IsNullOrEmpty(AccessToken)
            ? "[EMPTY]"
            : AccessToken.Length <= 8
                ? "[REDACTED]"
                : $"{AccessToken[..8]}...[REDACTED]";

        return $"DkmhSession {{ AccessToken = {redactedToken}, ExpiresAt = {ExpiresAt.ToLocalTime():dd/MM/yyyy HH:mm:ss} }}";
    }
}

public record HtqlSession(
    IReadOnlyDictionary<string, string> Cookies,
    DateTimeOffset ExpiresAt
)
{
    public Guid InstanceId { get; init; } = Guid.NewGuid();

    public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresAt;

    public override string ToString()
    {
        var cookiesStr = Cookies is not null
            ? string.Join(", ", Cookies.Keys.Select(key => $"{key}=[REDACTED]"))
            : "null";

        return $"HtqlSession {{ InstanceId = {InstanceId}, Cookies = [ {cookiesStr} ], ExpiresAt = {ExpiresAt.ToLocalTime():dd/MM/yyyy HH:mm:ss} }}";
    }
}

public record CtuSession(
    DkmhSession Dkmh,
    HtqlSession? Htql
)
{
    public StudentProfile Profile => Dkmh.Profile;

    public string StudentId => Profile.Mssv;

    // Chỉ kết thúc phiên chính khi phân hệ Dkmh (JWT) hết hạn
    public bool IsExpired => Dkmh.IsExpired;

    public bool IsHtqlExpired => Htql is null || Htql.IsExpired;

    public override string ToString()
    {
        return $"CtuSession {{ \n" +
               $"  Dkmh = {Dkmh},\n" +
               $"  Htql = {Htql?.ToString() ?? "null"},\n" +
               $"  Profile = {Profile}\n" +
               $"}}";
    }
}