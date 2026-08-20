using System.Security.Cryptography;
using System.Text;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Windows;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationEvidenceRulesTests
{
    [Fact]
    public void Normalize_accepts_valid_outputs()
    {
        var outputs =
            ArtimationEvidenceRules.NormalizeOutputs(
                new[]
                {
                    Descriptor(
                        "primary",
                        "evidence.json",
                        true)
                });

        Assert.Single(outputs);
        Assert.Equal(
            "primary",
            outputs[0].OutputKey);
    }

    [Fact]
    public void Normalize_requires_exactly_one_primary()
    {
        Assert.Throws<
            ArtimationEvidenceValidationException>(
                () =>
                    ArtimationEvidenceRules.NormalizeOutputs(
                        new[]
                        {
                            Descriptor(
                                "one",
                                "one.json",
                                false)
                        }));
    }

    [Fact]
    public void Normalize_rejects_duplicate_output_keys()
    {
        Assert.Throws<
            ArtimationEvidenceValidationException>(
                () =>
                    ArtimationEvidenceRules.NormalizeOutputs(
                        new[]
                        {
                            Descriptor(
                                "same",
                                "one.json",
                                true),

                            Descriptor(
                                "same",
                                "two.json",
                                false)
                        }));
    }

    [Fact]
    public void Normalize_rejects_secret_metadata()
    {
        var descriptor =
            Descriptor(
                "primary",
                "evidence.json",
                true) with
                {
                    SourceMetadataJson =
                        """{"accessToken":"secret"}"""
                };

        var exception =
            Assert.Throws<
                ArtimationEvidenceValidationException>(
                    () =>
                        ArtimationEvidenceRules
                            .NormalizeOutputs(
                                new[]
                                {
                                    descriptor
                                }));

        Assert.Equal(
            "artimation.evidence.metadata_secret_forbidden",
            exception.Code);
    }

    [Fact]
    public void Manifest_fingerprint_is_deterministic()
    {
        var outputs =
            new[]
            {
                Descriptor(
                    "primary",
                    "evidence.json",
                    true)
            };

        Assert.Equal(
            ArtimationEvidenceRules
                .ComputeManifestFingerprint(outputs),
            ArtimationEvidenceRules
                .ComputeManifestFingerprint(outputs));
    }

    [Fact]
    public void Web_runner_adapter_verifies_captured_hash()
    {
        var bytes =
            Encoding.UTF8.GetBytes(
                "png-test");

        var result =
            new WebRunnerExecutionResult(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                true,
                DateTime.UtcNow.AddSeconds(-2),
                DateTime.UtcNow,
                null,
                null,
                new Dictionary<string, string>(),
                new[]
                {
                    new WebRunnerCapturedFile(
                        "capture.png",
                        "image/png",
                        bytes,
                        Hash(bytes))
                },
                null,
                null);

        var payloads =
            ArtimationEvidenceRules
                .FromWebRunner(result);

        Assert.Single(payloads);
        Assert.True(
            payloads[0].Descriptor.IsPrimary);
    }

    [Fact]
    public void Web_runner_structured_output_becomes_primary()
    {
        var result =
            new WebRunnerExecutionResult(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                true,
                DateTime.UtcNow.AddSeconds(-2),
                DateTime.UtcNow,
                null,
                "Portal",
                new Dictionary<string, string>
                {
                    ["setting"] =
                        "enabled"
                },
                Array.Empty<WebRunnerCapturedFile>(),
                null,
                null);

        var payloads =
            ArtimationEvidenceRules
                .FromWebRunner(result);

        Assert.Single(payloads);

        Assert.Equal(
            "web.structured",
            payloads[0].Descriptor.OutputKey);

        Assert.True(
            payloads[0].Descriptor.IsPrimary);
    }

    [Fact]
    public void Windows_runner_adapter_verifies_hash()
    {
        const string content =
            """{"enabled":true}""";

        var bytes =
            Encoding.UTF8.GetBytes(
                content);

        var result =
            new WindowsRunnerExecutionResult(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                true,
                DateTime.UtcNow.AddSeconds(-2),
                DateTime.UtcNow,
                new[]
                {
                    new WindowsRunnerStepResult(
                        "registry",
                        WindowsRunnerStepKind.RegistryValue,
                        "application/json",
                        content,
                        Hash(bytes))
                },
                null,
                null);

        var payloads =
            ArtimationEvidenceRules
                .FromWindowsRunner(result);

        Assert.Single(payloads);

        Assert.True(
            payloads[0].Descriptor.IsPrimary);
    }

    private static ArtimationEvidenceOutputDescriptor
        Descriptor(
            string key,
            string fileName,
            bool primary)
    {
        return new ArtimationEvidenceOutputDescriptor(
            key,
            ArtimationEvidenceOutputKinds.Structured,
            fileName,
            "application/json",
            10,
            new string('a', 64),
            primary,
            DateTime.UtcNow,
            "{}");
    }

    private static string Hash(
        byte[] bytes) =>
        Convert
            .ToHexString(
                SHA256.HashData(bytes))
            .ToLowerInvariant();
}