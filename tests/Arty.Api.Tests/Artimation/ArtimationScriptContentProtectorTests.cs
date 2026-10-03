using Arty.Api.Services.Artimation;
using Arty.Api.Services.Secrets;
using Microsoft.Extensions.Configuration;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationScriptContentProtectorTests
{
    [Fact]
    public async Task Round_trip_restores_exact_script_content()
    {
        var protector = CreateProtector();
        var owner = Guid.NewGuid();
        var script = Guid.NewGuid();

        const string content =
            "param([string]$TenantId)`n'hello'`n";

        var encrypted =
            await protector.ProtectAsync(
                owner,
                script,
                "draft",
                content);

        var restored =
            await protector.UnprotectAsync(
                owner,
                script,
                "draft",
                encrypted.Ciphertext,
                encrypted.KeyId,
                encrypted.Algorithm);

        Assert.Equal(content, restored);
    }

    [Fact]
    public async Task Same_plaintext_uses_randomized_ciphertext()
    {
        var protector = CreateProtector();
        var owner = Guid.NewGuid();
        var script = Guid.NewGuid();

        var first =
            await protector.ProtectAsync(
                owner,
                script,
                "draft",
                "content");

        var second =
            await protector.ProtectAsync(
                owner,
                script,
                "draft",
                "content");

        Assert.NotEqual(
            first.Ciphertext,
            second.Ciphertext);
    }

    [Fact]
    public async Task Ciphertext_is_bound_to_script_identity()
    {
        var protector = CreateProtector();
        var owner = Guid.NewGuid();

        var encrypted =
            await protector.ProtectAsync(
                owner,
                Guid.NewGuid(),
                "draft",
                "content");

        var exception =
            await Assert.ThrowsAsync<
                ArtimationScriptProtectionException>(
                    () =>
                        protector.UnprotectAsync(
                            owner,
                            Guid.NewGuid(),
                            "draft",
                            encrypted.Ciphertext,
                            encrypted.KeyId,
                            encrypted.Algorithm));

        Assert.Equal(
            "artimation.script.protection.integrity_failed",
            exception.Code);
    }

    [Fact]
    public async Task Tampering_fails_closed()
    {
        var protector = CreateProtector();
        var owner = Guid.NewGuid();
        var script = Guid.NewGuid();

        var encrypted =
            await protector.ProtectAsync(
                owner,
                script,
                "draft",
                "content");

        var bytes =
            Convert.FromBase64String(
                encrypted.Ciphertext);

        bytes[^1] ^= 0x01;

        await Assert.ThrowsAsync<
            ArtimationScriptProtectionException>(
                () =>
                    protector.UnprotectAsync(
                        owner,
                        script,
                        "draft",
                        Convert.ToBase64String(bytes),
                        encrypted.KeyId,
                        encrypted.Algorithm));
    }

    [Fact]
    public async Task Missing_key_configuration_fails_closed()
    {
        var configuration =
            new ConfigurationBuilder()
                .AddInMemoryCollection(
                    new Dictionary<string, string?>())
                .Build();

        var protector =
            new ArtimationScriptContentProtector(
                configuration,
                new FixedSecretResolver(Key()));

        var exception =
            await Assert.ThrowsAsync<
                ArtimationScriptProtectionException>(
                    () =>
                        protector.ProtectAsync(
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            "draft",
                            "content"));

        Assert.Equal(
            "artimation.script.protection.current_key_unavailable",
            exception.Code);
    }

    private static ArtimationScriptContentProtector
        CreateProtector()
    {
        const string keyId =
            "script-key-2026-10";

        var configuration =
            new ConfigurationBuilder()
                .AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        [
                            "Artimation:Scripts:ContentProtection:CurrentKeyId"
                        ] = keyId,
                        [
                            "Artimation:Scripts:ContentProtection:Keys:" +
                            keyId
                        ] = "secretref:env:ARTY_SCRIPT_TEST_KEY"
                    })
                .Build();

        return new(
            configuration,
            new FixedSecretResolver(Key()));
    }

    private static string Key()
    {
        return Convert.ToBase64String(
            Enumerable.Range(1, 32)
                .Select(value => (byte)value)
                .ToArray());
    }

    private sealed class FixedSecretResolver
        : ISecretReferenceResolver
    {
        private readonly string _secret;

        public FixedSecretResolver(
            string secret)
        {
            _secret = secret;
        }

        public Task<string> ResolveAsync(
            string secretReference,
            CancellationToken cancellationToken = default)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            Assert.StartsWith(
                "secretref:",
                secretReference);

            return Task.FromResult(_secret);
        }
    }
}