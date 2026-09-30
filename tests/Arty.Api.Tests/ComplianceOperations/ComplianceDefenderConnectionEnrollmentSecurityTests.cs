using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Api.Services.Secrets;
using Microsoft.Extensions.Configuration;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceDefenderConnectionEnrollmentSecurityTests
{
    [Fact]
    public async Task
        Package_signature_is_deterministic_and_validates()
    {
        var resolver =
            new FixedSecretResolver(
                new string(
                    's',
                    64));

        var security =
            new
                ComplianceDefenderConnectionEnrollmentSecurity(
                    Configuration(),
                    resolver);

        var instance =
            Guid.NewGuid();

        var target =
            Guid.NewGuid();

        var enrollment =
            Guid.NewGuid();

        var fingerprint =
            new string(
                'a',
                64);

        var expires =
            DateTime.UtcNow
                .AddMinutes(
                    15);

        var first =
            await security
                .CreatePackageSignatureAsync(
                    instance,
                    target,
                    enrollment,
                    fingerprint,
                    expires);

        var second =
            await security
                .CreatePackageSignatureAsync(
                    instance,
                    target,
                    enrollment,
                    fingerprint,
                    expires);

        Assert.Equal(
            first,
            second);

        Assert.Equal(
            64,
            first.Length);

        Assert.True(
            await security
                .ValidatePackageSignatureAsync(
                    instance,
                    target,
                    enrollment,
                    fingerprint,
                    expires,
                    first));
    }

    [Fact]
    public async Task
        Package_signature_rejects_tampered_coordinates()
    {
        var security =
            new
                ComplianceDefenderConnectionEnrollmentSecurity(
                    Configuration(),
                    new FixedSecretResolver(
                        new string(
                            's',
                            64)));

        var instance =
            Guid.NewGuid();

        var target =
            Guid.NewGuid();

        var enrollment =
            Guid.NewGuid();

        var fingerprint =
            new string(
                'a',
                64);

        var expires =
            DateTime.UtcNow
                .AddMinutes(
                    15);

        var signature =
            await security
                .CreatePackageSignatureAsync(
                    instance,
                    target,
                    enrollment,
                    fingerprint,
                    expires);

        Assert.False(
            await security
                .ValidatePackageSignatureAsync(
                    instance,
                    Guid.NewGuid(),
                    enrollment,
                    fingerprint,
                    expires,
                    signature));

        Assert.False(
            await security
                .ValidatePackageSignatureAsync(
                    instance,
                    target,
                    enrollment,
                    new string(
                        'b',
                        64),
                    expires,
                    signature));

        Assert.False(
            await security
                .ValidatePackageSignatureAsync(
                    instance,
                    target,
                    enrollment,
                    fingerprint,
                    expires.AddSeconds(
                        1),
                    signature));
    }

    [Fact]
    public async Task
        Package_signing_requires_opaque_secret_reference()
    {
        var configuration =
            new ConfigurationBuilder()
                .AddInMemoryCollection(
                    new Dictionary<string, string?>())
                .Build();

        var security =
            new
                ComplianceDefenderConnectionEnrollmentSecurity(
                    configuration,
                    new FixedSecretResolver(
                        new string(
                            's',
                            64)));

        await Assert.ThrowsAsync<
            InvalidOperationException>(
            () =>
                security.CreatePackageSignatureAsync(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    new string(
                        'a',
                        64),
                    DateTime.UtcNow.AddMinutes(
                        15)));
    }

    private static IConfiguration Configuration()
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    [
                        ComplianceDefenderConnectionEnrollmentSecurity
                            .SecretReferenceConfigurationKey
                    ] =
                        "secretref:test:defender-enrollment-signing"
                })
            .Build();
    }

    private sealed class FixedSecretResolver
        : ISecretReferenceResolver
    {
        private readonly string
            _secret;

        public FixedSecretResolver(
            string secret)
        {
            _secret =
                secret;
        }

        public Task<string> ResolveAsync(
            string reference,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Assert.StartsWith(
                "secretref:",
                reference,
                StringComparison.OrdinalIgnoreCase);

            return Task.FromResult(
                _secret);
        }
    }
}