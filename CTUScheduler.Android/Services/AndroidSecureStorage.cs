using System;
using System.IO;
using System.Text;
using Android.Security.Keystore;
using CTUScheduler.AppServices.Abstractions;
using Java.Security;
using Javax.Crypto;
using Javax.Crypto.Spec;
using AndroidApplication = global::Android.App.Application;
using CipherMode = Javax.Crypto.CipherMode;

namespace CTUScheduler.Android.Services;

internal sealed class AndroidSecureStorage : ISecureStorage
{
    private const string KeyStoreName = "AndroidKeyStore";
    private const string KeyAlias = "ctu_scheduler_session";
    private const string Transformation = "AES/GCM/NoPadding";
    private const int IvLength = 12;
    private const int TagLengthBits = 128;

    // NoBackupFilesDir: khoá Keystore không theo bản sao lưu nên file khôi phục sang máy khác cũng không giải mã được
    private static string FilePath => Path.Combine(
        AndroidApplication.Context.NoBackupFilesDir?.AbsolutePath
        ?? throw new InvalidOperationException("Không thể truy cập thư mục riêng của ứng dụng."),
        "session.bin");

    public string? Read()
    {
        if (!File.Exists(FilePath)) return null;

        var payload = File.ReadAllBytes(FilePath);
        using var cipher = CreateCipher();
        using var parameters = new GCMParameterSpec(TagLengthBits, payload, 0, IvLength);
        cipher.Init(CipherMode.DecryptMode, GetOrCreateKey(), parameters);
        var plain = cipher.DoFinal(payload, IvLength, payload.Length - IvLength)
                    ?? throw new InvalidOperationException("Giải mã phiên không trả về dữ liệu.");
        return Encoding.UTF8.GetString(plain);
    }

    public void Write(string value)
    {
        using var cipher = CreateCipher();
        cipher.Init(CipherMode.EncryptMode, GetOrCreateKey());
        var iv = cipher.GetIV();
        var encrypted = cipher.DoFinal(Encoding.UTF8.GetBytes(value));
        if (iv is not { Length: IvLength } || encrypted is null)
            throw new InvalidOperationException("Mã hoá phiên thất bại.");

        File.WriteAllBytes(FilePath, [.. iv, .. encrypted]);
    }

    public void Delete() => File.Delete(FilePath);

    private static Cipher CreateCipher() => Cipher.GetInstance(Transformation)
        ?? throw new InvalidOperationException("Thiết bị không hỗ trợ AES-GCM.");

    private static IKey GetOrCreateKey()
    {
        var keyStore = KeyStore.GetInstance(KeyStoreName)
                       ?? throw new InvalidOperationException("Thiết bị không hỗ trợ Android Keystore.");
        keyStore.Load(null);
        if (keyStore.GetKey(KeyAlias, null) is { } existing) return existing;

        var generator = KeyGenerator.GetInstance(KeyProperties.KeyAlgorithmAes, KeyStoreName)
                        ?? throw new InvalidOperationException("Không tạo được khoá trong Android Keystore.");
        generator.Init(new KeyGenParameterSpec.Builder(KeyAlias, KeyStorePurpose.Encrypt | KeyStorePurpose.Decrypt)
            .SetBlockModes(KeyProperties.BlockModeGcm)
            .SetEncryptionPaddings(KeyProperties.EncryptionPaddingNone)
            .Build());
        return generator.GenerateKey()
               ?? throw new InvalidOperationException("Không tạo được khoá trong Android Keystore.");
    }
}
