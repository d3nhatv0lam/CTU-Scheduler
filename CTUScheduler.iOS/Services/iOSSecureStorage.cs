using System;
using CTUScheduler.AppServices.Abstractions;
using Foundation;
using Security;

namespace CTUScheduler.iOS.Services;

internal sealed class iOSSecureStorage : ISecureStorage
{
    private const string ServiceName = "io.github.ctuscheduler.app";
    private const string AccountName = "session";

    public string? Read()
    {
        using var query = CreateQuery();
        using var data = SecKeyChain.QueryAsData(query, false, out var status);
        if (status == SecStatusCode.ItemNotFound) return null;
        ThrowIfFailed(status);
        return data is null ? null : NSString.FromData(data, NSStringEncoding.UTF8)?.ToString();
    }

    public void Write(string value)
    {
        Delete();
        using var record = CreateQuery();
        record.ValueData = NSData.FromString(value, NSStringEncoding.UTF8);
        // ThisDeviceOnly: không theo bản sao lưu sang máy khác; AfterFirstUnlock: vẫn ghi được khi màn hình khoá
        record.Accessible = SecAccessible.AfterFirstUnlockThisDeviceOnly;
        ThrowIfFailed(SecKeyChain.Add(record));
    }

    public void Delete()
    {
        using var query = CreateQuery();
        var status = SecKeyChain.Remove(query);
        if (status != SecStatusCode.ItemNotFound) ThrowIfFailed(status);
    }

    private static SecRecord CreateQuery() => new(SecKind.GenericPassword)
    {
        Service = ServiceName,
        Account = AccountName
    };

    private static void ThrowIfFailed(SecStatusCode status)
    {
        if (status != SecStatusCode.Success)
            throw new InvalidOperationException($"Keychain trả về lỗi {status}.");
    }
}
