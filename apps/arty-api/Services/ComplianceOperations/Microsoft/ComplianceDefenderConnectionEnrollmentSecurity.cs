using System.Security.Cryptography;
using System.Text;
using Arty.Api.Services.Secrets;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public interface
    IComplianceDefenderConnectionEnrollmentSecurity
{
    Task<string> CreatePackageSignatureAsync(
        Guid artyInstanceId,
        Guid targetOrganizationId,
        Guid enrollmentId,
        string packageFingerprint,
        DateTime expiresAtUtc,
        CancellationToken cancellationToken = default);

    Task<bool> ValidatePackageSignatureAsync(
        Guid artyInstanceId,
        Guid targetOrganizationId,
        Guid enrollmentId,
        string packageFingerprint,
        DateTime expiresAtUtc,
        string? suppliedSignature,
        CancellationToken cancellationToken = default);
}

public sealed class
    ComplianceDefenderConnectionEnrollmentSecurity
    : IComplianceDefenderConnectionEnrollmentSecurity
{
    public const string
        SecretReferenceConfigurationKey =
            "ComplianceOperations:DefenderEnrollment:SigningSecretReference";

    private const int MinimumSecretBytes =
        32;

    private readonly IConfiguration
        _configuration;

    private readonly ISecretReferenceResolver
        _secretResolver;

    public ComplianceDefenderConnectionEnrollmentSecurity(
        IConfiguration configuration,
        ISecretReferenceResolver secretResolver)
    {
        _configuration =
            configuration ??
            throw new ArgumentNullException(
                nameof(configuration));

        _secretResolver =
            secretResolver ??
            throw new ArgumentNullException(
                nameof(secretResolver));
    }

    public async Task<string>
        CreatePackageSignatureAsync(
            Guid artyInstanceId,
            Guid targetOrganizationId,
            Guid enrollmentId,
            string packageFingerprint,
            DateTime expiresAtUtc,
            CancellationToken cancellationToken = default)
    {
        ValidateCoordinates(
            artyInstanceId,
            targetOrganizationId,
            enrollmentId,
            packageFingerprint,
            expiresAtUtc);

        var secret =
            await ResolveSecretAsync(
                cancellationToken);

        return ComputeMac(
            secret,
            CanonicalPayload(
                artyInstanceId,
                targetOrganizationId,
                enrollmentId,
                packageFingerprint,
                expiresAtUtc));
    }

    public async Task<bool>
        ValidatePackageSignatureAsync(
            Guid artyInstanceId,
            Guid targetOrganizationId,
            Guid enrollmentId,
            string packageFingerprint,
            DateTime expiresAtUtc,
            string? suppliedSignature,
            CancellationToken cancellationToken = default)
    {
        if (
            string.IsNullOrWhiteSpace(
                suppliedSignature))
        {
            return false;
        }

        string expected;

        try
        {
            expected =
                await CreatePackageSignatureAsync(
                    artyInstanceId,
                    targetOrganizationId,
                    enrollmentId,
                    packageFingerprint,
                    expiresAtUtc,
                    cancellationToken);
        }
        catch (
            ArgumentException)
        {
            return false;
        }

        return FixedTimeOpaqueEquals(
            expected,
            suppliedSignature.Trim());
    }

    public static bool FixedTimeOpaqueEquals(
        string expected,
        string? supplied)
    {
        if (
            string.IsNullOrWhiteSpace(
                expected) ||
            string.IsNullOrWhiteSpace(
                supplied))
        {
            return false;
        }

        var expectedBytes =
            Encoding.UTF8.GetBytes(
                expected);

        var suppliedBytes =
            Encoding.UTF8.GetBytes(
                supplied.Trim());

        return
            expectedBytes.Length ==
                suppliedBytes.Length &&
            CryptographicOperations.FixedTimeEquals(
                expectedBytes,
                suppliedBytes);
    }

    private async Task<byte[]> ResolveSecretAsync(
        CancellationToken cancellationToken)
    {
        var reference =
            _configuration[
                SecretReferenceConfigurationKey];

        if (
            string.IsNullOrWhiteSpace(
                reference) ||
            !reference.Trim().StartsWith(
                "secretref:",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Microsoft Defender enrollment signing secret reference is not configured.");
        }

        var secret =
            await _secretResolver.ResolveAsync(
                reference.Trim(),
                cancellationToken);

        var bytes =
            Encoding.UTF8.GetBytes(
                secret);

        if (
            bytes.Length <
                MinimumSecretBytes)
        {
            throw new InvalidOperationException(
                "Microsoft Defender enrollment signing secret must contain at least 32 bytes.");
        }

        return bytes;
    }

    private static string CanonicalPayload(
        Guid artyInstanceId,
        Guid targetOrganizationId,
        Guid enrollmentId,
        string packageFingerprint,
        DateTime expiresAtUtc)
    {
        return string.Join(
            "|",
            "arty-defender-enrollment-v1",
            artyInstanceId.ToString("D"),
            targetOrganizationId.ToString("D"),
            enrollmentId.ToString("D"),
            packageFingerprint.Trim().ToLowerInvariant(),
            expiresAtUtc
                .ToUniversalTime()
                .Ticks
                .ToString(
                    System.Globalization
                        .CultureInfo
                        .InvariantCulture));
    }

    private static string ComputeMac(
        byte[] secret,
        string value)
    {
        using var hmac =
            new HMACSHA256(
                secret);

        return Convert
            .ToHexString(
                hmac.ComputeHash(
                    Encoding.UTF8.GetBytes(
                        value)))
            .ToLowerInvariant();
    }

    private static void ValidateCoordinates(
        Guid artyInstanceId,
        Guid targetOrganizationId,
        Guid enrollmentId,
        string packageFingerprint,
        DateTime expiresAtUtc)
    {
        if (
            artyInstanceId ==
                Guid.Empty ||
            targetOrganizationId ==
                Guid.Empty ||
            enrollmentId ==
                Guid.Empty)
        {
            throw new ArgumentException(
                "Defender enrollment signing requires non-empty instance, organization, and enrollment identifiers.");
        }

        if (
            string.IsNullOrWhiteSpace(
                packageFingerprint) ||
            packageFingerprint.Length !=
                64 ||
            packageFingerprint.Any(
                value =>
                    !Uri.IsHexDigit(
                        value)))
        {
            throw new ArgumentException(
                "Defender enrollment package fingerprint must be SHA-256 hexadecimal.");
        }

        if (
            expiresAtUtc ==
                default)
        {
            throw new ArgumentException(
                "Defender enrollment package expiration is required.");
        }
    }
}