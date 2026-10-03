using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Arty.Api.Services.Secrets;
using Arty.Application.Artimation.Scripts;

namespace Arty.Api.Services.Artimation;

public sealed record ArtimationProtectedScriptContent(
    string Ciphertext,
    string KeyId,
    string Algorithm);

public interface IArtimationScriptContentProtector
{
    Task<ArtimationProtectedScriptContent> ProtectAsync(
        Guid ownerOrganizationId,
        Guid scriptDefinitionId,
        string purpose,
        string plaintext,
        CancellationToken cancellationToken = default);

    Task<string> UnprotectAsync(
        Guid ownerOrganizationId,
        Guid scriptDefinitionId,
        string purpose,
        string ciphertext,
        string keyId,
        string algorithm,
        CancellationToken cancellationToken = default);
}

public sealed class ArtimationScriptProtectionException
    : Exception
{
    public ArtimationScriptProtectionException(
        int statusCode,
        string code,
        string message)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}

public sealed class ArtimationScriptContentProtector
    : IArtimationScriptContentProtector
{
    private const string ConfigurationPrefix =
        "Artimation:Scripts:ContentProtection";

    private const byte EnvelopeVersion = 1;
    private const int NonceBytes = 12;
    private const int TagBytes = 16;

    private static readonly Regex KeyIdPattern =
        new(
            "^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    private readonly IConfiguration _configuration;
    private readonly ISecretReferenceResolver _secretResolver;

    public ArtimationScriptContentProtector(
        IConfiguration configuration,
        ISecretReferenceResolver secretResolver)
    {
        _configuration = configuration ??
            throw new ArgumentNullException(
                nameof(configuration));

        _secretResolver = secretResolver ??
            throw new ArgumentNullException(
                nameof(secretResolver));
    }

    public async Task<ArtimationProtectedScriptContent>
        ProtectAsync(
            Guid ownerOrganizationId,
            Guid scriptDefinitionId,
            string purpose,
            string plaintext,
            CancellationToken cancellationToken = default)
    {
        ValidateIdentity(
            ownerOrganizationId,
            scriptDefinitionId,
            purpose);

        ArgumentNullException.ThrowIfNull(plaintext);

        var keyId = CurrentKeyId();

        var key =
            await ResolveKeyAsync(
                keyId,
                cancellationToken);

        try
        {
            var nonce =
                RandomNumberGenerator.GetBytes(
                    NonceBytes);

            var plaintextBytes =
                Encoding.UTF8.GetBytes(
                    plaintext);

            var encrypted =
                new byte[plaintextBytes.Length];

            var tag =
                new byte[TagBytes];

            using var aes =
                new AesGcm(
                    key,
                    TagBytes);

            aes.Encrypt(
                nonce,
                plaintextBytes,
                encrypted,
                tag,
                AssociatedData(
                    ownerOrganizationId,
                    scriptDefinitionId,
                    purpose));

            var envelope =
                new byte[
                    1 +
                    NonceBytes +
                    TagBytes +
                    encrypted.Length];

            envelope[0] = EnvelopeVersion;

            Buffer.BlockCopy(
                nonce,
                0,
                envelope,
                1,
                NonceBytes);

            Buffer.BlockCopy(
                tag,
                0,
                envelope,
                1 + NonceBytes,
                TagBytes);

            Buffer.BlockCopy(
                encrypted,
                0,
                envelope,
                1 + NonceBytes + TagBytes,
                encrypted.Length);

            return new(
                Convert.ToBase64String(
                    envelope),
                keyId,
                ArtimationScriptContentProtectionAlgorithms
                    .Aes256Gcm);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(
                key);
        }
    }

    public async Task<string> UnprotectAsync(
        Guid ownerOrganizationId,
        Guid scriptDefinitionId,
        string purpose,
        string ciphertext,
        string keyId,
        string algorithm,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentity(
            ownerOrganizationId,
            scriptDefinitionId,
            purpose);

        if (
            string.IsNullOrWhiteSpace(ciphertext) ||
            string.IsNullOrWhiteSpace(keyId) ||
            !KeyIdPattern.IsMatch(keyId) ||
            !string.Equals(
                algorithm,
                ArtimationScriptContentProtectionAlgorithms
                    .Aes256Gcm,
                StringComparison.Ordinal))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "artimation.script.protection.envelope_invalid",
                "Persisted governed Script content protection metadata is invalid.");
        }

        byte[] envelope;

        try
        {
            envelope =
                Convert.FromBase64String(
                    ciphertext);
        }
        catch (FormatException)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "artimation.script.protection.ciphertext_invalid",
                "Persisted governed Script ciphertext is invalid.");
        }

        if (
            envelope.Length <
                1 + NonceBytes + TagBytes ||
            envelope[0] != EnvelopeVersion)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "artimation.script.protection.ciphertext_invalid",
                "Persisted governed Script ciphertext envelope is invalid.");
        }

        var nonce =
            envelope
                .AsSpan(
                    1,
                    NonceBytes)
                .ToArray();

        var tag =
            envelope
                .AsSpan(
                    1 + NonceBytes,
                    TagBytes)
                .ToArray();

        var encryptedLength =
            envelope.Length -
            1 -
            NonceBytes -
            TagBytes;

        var encrypted =
            envelope
                .AsSpan(
                    1 + NonceBytes + TagBytes,
                    encryptedLength)
                .ToArray();

        var plaintext =
            new byte[encryptedLength];

        var key =
            await ResolveKeyAsync(
                keyId,
                cancellationToken);

        try
        {
            using var aes =
                new AesGcm(
                    key,
                    TagBytes);

            try
            {
                aes.Decrypt(
                    nonce,
                    encrypted,
                    tag,
                    plaintext,
                    AssociatedData(
                        ownerOrganizationId,
                        scriptDefinitionId,
                        purpose));
            }
            catch (CryptographicException)
            {
                throw Failure(
                    StatusCodes.Status409Conflict,
                    "artimation.script.protection.integrity_failed",
                    "Governed Script ciphertext integrity validation failed.");
            }

            return Encoding.UTF8.GetString(
                plaintext);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(
                key);

            CryptographicOperations.ZeroMemory(
                plaintext);
        }
    }

    private string CurrentKeyId()
    {
        var keyId =
            _configuration[
                ConfigurationPrefix +
                ":CurrentKeyId"]?
                .Trim();

        if (
            string.IsNullOrWhiteSpace(keyId) ||
            !KeyIdPattern.IsMatch(keyId))
        {
            throw Failure(
                StatusCodes.Status503ServiceUnavailable,
                "artimation.script.protection.current_key_unavailable",
                "Governed Script content protection is not configured.");
        }

        return keyId;
    }

    private async Task<byte[]> ResolveKeyAsync(
        string keyId,
        CancellationToken cancellationToken)
    {
        if (!KeyIdPattern.IsMatch(keyId))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "artimation.script.protection.key_id_invalid",
                "Persisted governed Script content protection Key ID is invalid.");
        }

        var reference =
            _configuration[
                ConfigurationPrefix +
                ":Keys:" +
                keyId]?
                .Trim();

        if (string.IsNullOrWhiteSpace(reference))
        {
            throw Failure(
                StatusCodes.Status503ServiceUnavailable,
                "artimation.script.protection.key_unavailable",
                "The governed Script content-protection key is unavailable.");
        }

        string resolved;

        try
        {
            resolved =
                await _secretResolver.ResolveAsync(
                    reference,
                    cancellationToken);
        }
        catch (SecretReferenceResolutionException)
        {
            throw Failure(
                StatusCodes.Status503ServiceUnavailable,
                "artimation.script.protection.key_unavailable",
                "The governed Script content-protection key is unavailable.");
        }

        byte[] key;

        try
        {
            key =
                Convert.FromBase64String(
                    resolved);
        }
        catch (FormatException)
        {
            throw Failure(
                StatusCodes.Status503ServiceUnavailable,
                "artimation.script.protection.key_invalid",
                "The governed Script content-protection key is invalid.");
        }

        if (key.Length != 32)
        {
            CryptographicOperations.ZeroMemory(
                key);

            throw Failure(
                StatusCodes.Status503ServiceUnavailable,
                "artimation.script.protection.key_invalid",
                "The governed Script content-protection key must contain exactly 256 bits.");
        }

        return key;
    }

    private static byte[] AssociatedData(
        Guid ownerOrganizationId,
        Guid scriptDefinitionId,
        string purpose)
    {
        return Encoding.UTF8.GetBytes(
            "arty.artimation.script.v1|" +
            ownerOrganizationId.ToString("D") +
            "|" +
            scriptDefinitionId.ToString("D") +
            "|" +
            purpose);
    }

    private static void ValidateIdentity(
        Guid ownerOrganizationId,
        Guid scriptDefinitionId,
        string purpose)
    {
        if (
            ownerOrganizationId == Guid.Empty ||
            scriptDefinitionId == Guid.Empty ||
            string.IsNullOrWhiteSpace(purpose) ||
            purpose.Length > 100)
        {
            throw Failure(
                StatusCodes.Status400BadRequest,
                "artimation.script.protection.identity_invalid",
                "Governed Script content-protection identity is invalid.");
        }
    }

    private static ArtimationScriptProtectionException
        Failure(
            int statusCode,
            string code,
            string message)
    {
        return new(
            statusCode,
            code,
            message);
    }
}