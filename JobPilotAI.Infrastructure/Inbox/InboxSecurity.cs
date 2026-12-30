using System.Security.Cryptography;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using JobPilotAI.Application.Configuration;

namespace JobPilotAI.Infrastructure.Inbox;

public interface IInboxTokenProtector { bool IsConfigured { get; } string Protect(string value); string Unprotect(string value); }
public sealed class InboxTokenProtector : IInboxTokenProtector
{
    private readonly byte[]? _key;
    public bool IsConfigured => _key is { Length: 32 };
    public InboxTokenProtector(IOptions<InboxSettings> options)
    {
        var value = options.Value.EncryptionKey;
        if (string.IsNullOrWhiteSpace(value)) return;
        try { var candidate = Convert.FromBase64String(value); if (candidate.Length == 32) _key = candidate; }
        catch (FormatException) { }
    }
    public string Protect(string value)
    {
        var key = _key ?? throw new InvalidOperationException("Inbox token encryption is not configured.");
        var nonce = RandomNumberGenerator.GetBytes(12); var plain = System.Text.Encoding.UTF8.GetBytes(value); var cipher = new byte[plain.Length]; var tag = new byte[16];
        using (var aes = new AesGcm(key, tag.Length)) aes.Encrypt(nonce, plain, cipher, tag);
        return "v1." + WebEncoders.Base64UrlEncode([.. nonce, .. tag, .. cipher]);
    }
    public string Unprotect(string value)
    {
        var key = _key ?? throw new InvalidOperationException("Inbox token encryption is not configured.");
        var bytes = WebEncoders.Base64UrlDecode(value.StartsWith("v1.", StringComparison.Ordinal) ? value[3..] : throw new CryptographicException("Unsupported encrypted token format."));
        if (bytes.Length < 28) throw new CryptographicException("Invalid encrypted token.");
        var plain = new byte[bytes.Length - 28]; using (var aes = new AesGcm(key, 16)) aes.Decrypt(bytes.AsSpan(0, 12), bytes.AsSpan(28), bytes.AsSpan(12, 16), plain);
        return System.Text.Encoding.UTF8.GetString(plain);
    }
}

internal static class InboxCrypto
{
    public static string Sha256(string input) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(input)));
    public static string RandomUrlToken(int bytes = 32) => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(bytes));
}
