using System.Security.Cryptography;
using System.Text;

namespace WindOps.MqttService.Ingestion.Licensing;

/// <summary>License settings (bound from "License"). Disabled by default so evaluation
/// and testing are never blocked; enable it in production.</summary>
public sealed class LicenseOptions
{
    public const string Section = "License";

    public bool Enabled { get; set; }
    public string? Key { get; set; }

    /// <summary>Shared secret the key checksum is derived from (set the same value in the key generator).</summary>
    public string Secret { get; set; } = "WINDOPS";
}

public sealed record LicenseCheckResult(bool IsValid, string Message, DateOnly? ExpiresUtc = null)
{
    public static LicenseCheckResult Ok(DateOnly expiry) => new(true, $"Licensed until {expiry:yyyy-MM-dd}.", expiry);
    public static LicenseCheckResult Fail(string reason) => new(false, reason);
}

public interface ILicenseValidator
{
    LicenseCheckResult Validate(string? key, DateOnly today);
}

/// <summary>
/// Self-contained license scheme: a key looks like <c>WINDOPS-YYYYMMDD-XXXXXXXX</c>, where the
/// last group is a checksum over the prefix + secret and YYYYMMDD is the expiry date. This is a
/// clean, working replacement for the legacy key protection; the exact legacy algorithm can be
/// dropped into this one class without touching the rest of the service.
/// </summary>
public sealed class KeyLicenseValidator : ILicenseValidator
{
    private readonly string _secret;
    public KeyLicenseValidator(string secret) => _secret = secret;

    public LicenseCheckResult Validate(string? key, DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(key))
            return LicenseCheckResult.Fail("No license key configured.");

        var parts = key.Trim().Split('-');
        if (parts.Length != 3 || parts[0] != "WINDOPS")
            return LicenseCheckResult.Fail("License key format is invalid (expected WINDOPS-YYYYMMDD-XXXXXXXX).");

        if (!DateOnly.TryParseExact(parts[1], "yyyyMMdd", out var expiry))
            return LicenseCheckResult.Fail("License key expiry segment is invalid.");

        if (!string.Equals(parts[2], Checksum(parts[0], parts[1], _secret), StringComparison.OrdinalIgnoreCase))
            return LicenseCheckResult.Fail("License key checksum does not match.");

        if (today > expiry)
            return LicenseCheckResult.Fail($"License expired on {expiry:yyyy-MM-dd}.");

        return LicenseCheckResult.Ok(expiry);
    }

    /// <summary>Generates a valid key for the given expiry — used by tooling / the key generator.</summary>
    public static string GenerateKey(DateOnly expiry, string secret = "WINDOPS")
    {
        string date = expiry.ToString("yyyyMMdd");
        return $"WINDOPS-{date}-{Checksum("WINDOPS", date, secret)}";
    }

    private static string Checksum(string prefix, string date, string secret)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{prefix}-{date}-{secret}"));
        return Convert.ToHexString(hash)[..8];
    }
}
