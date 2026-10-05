using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Windows;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationPowerShellEvidenceTests
{
    [Fact]
    public void Published_outputs_keep_declared_primary_exact_bytes_and_safe_provenance()
    {
        var request = Request();
        var result = Result(request);
        var payloads = ArtimationEvidenceRules.FromPowerShellRunner(result, request);
        Assert.Equal(2, payloads.Count);
        var primary = Assert.Single(payloads, x => x.Descriptor.IsPrimary);
        Assert.Equal("users", primary.Descriptor.OutputKey);
        Assert.Equal("Entra_Users.csv", primary.Descriptor.FileName);
        Assert.Equal(ArtimationEvidenceOutputKinds.CapturedFile, primary.Descriptor.Kind);
        Assert.Equal(result.Outputs[0].Content, primary.Content);
        Assert.NotSame(result.Outputs[0].Content, primary.Content);
        Assert.Equal(Hash(primary.Content), primary.Descriptor.Sha256Hex);
        using var provenance = JsonDocument.Parse(primary.Descriptor.SourceMetadataJson);
        Assert.Equal(request.TargetOrganizationId, provenance.RootElement.GetProperty("TargetOrganizationId").GetGuid());
        Assert.Equal(request.ScriptVersionId, provenance.RootElement.GetProperty("ScriptVersionId").GetGuid());
        Assert.All(payloads, x => Assert.DoesNotContain("untrusted-marker", x.Descriptor.SourceMetadataJson));
        var structured = Assert.Single(payloads, x => !x.Descriptor.IsPrimary);
        Assert.Equal(ArtimationEvidenceOutputKinds.Structured, structured.Descriptor.Kind);
        Assert.Equal("metadata.metadata.json", structured.Descriptor.FileName);
    }

    [Theory]
    [InlineData("execution")]
    [InlineData("actor")]
    [InlineData("target")]
    [InlineData("assessment")]
    [InlineData("recipe")]
    [InlineData("recipe-version")]
    [InlineData("runner")]
    [InlineData("machine")]
    [InlineData("connection")]
    [InlineData("connection-version")]
    [InlineData("connection-hash")]
    [InlineData("script")]
    [InlineData("script-version")]
    [InlineData("publication-hash")]
    [InlineData("source-hash")]
    [InlineData("runtime")]
    public void Every_execution_identity_is_checked(string field)
    {
        var request = Request();
        var result = Result(request);
        result = field switch
        {
            "execution" => result with { ExecutionId = Guid.NewGuid() },
            "actor" => result with { ActorOrganizationId = Guid.NewGuid() },
            "target" => result with { TargetOrganizationId = Guid.NewGuid() },
            "assessment" => result with { AssessmentId = Guid.NewGuid() },
            "recipe" => result with { ArtimationDefinitionId = Guid.NewGuid() },
            "recipe-version" => result with { ArtimationVersionId = Guid.NewGuid() },
            "runner" => result with { RunnerInstanceId = Guid.NewGuid() },
            "machine" => result with { TargetMachineId = Guid.NewGuid() },
            "connection" => result with { ConnectionId = Guid.NewGuid() },
            "connection-version" => result with { ConnectionVersionId = Guid.NewGuid() },
            "connection-hash" => result with { ConnectionFingerprint = new string('f', 64) },
            "script" => result with { ScriptDefinitionId = Guid.NewGuid() },
            "script-version" => result with { ScriptVersionId = Guid.NewGuid() },
            "publication-hash" => result with { ScriptPublicationFingerprint = new string('f', 64) },
            "source-hash" => result with { ScriptContentSha256 = new string('f', 64) },
            "runtime" => result with { RuntimeEngine = ArtimationScriptRuntimeEngines.PowerShell7 },
            _ => throw new InvalidOperationException()
        };
        var error = Assert.Throws<ArtimationEvidenceValidationException>(
            () => ArtimationEvidenceRules.FromPowerShellRunner(result, request));
        Assert.Equal("artimation.evidence.powershell.identity_mismatch", error.Code);
    }

    [Theory]
    [InlineData("failed")]
    [InlineData("error-on-success")]
    [InlineData("missing")]
    [InlineData("duplicate")]
    [InlineData("unknown")]
    [InlineData("kind")]
    [InlineData("file")]
    [InlineData("type")]
    [InlineData("content")]
    [InlineData("hash")]
    [InlineData("empty")]
    [InlineData("null-content")]
    [InlineData("typed-json")]
    [InlineData("typed-metadata")]
    [InlineData("local-time")]
    [InlineData("reversed-time")]
    public void Invalid_result_cannot_create_any_evidence(string invalid)
    {
        var request = Request();
        var result = Result(request);
        var output = result.Outputs[0];
        result = invalid switch
        {
            "failed" => result with { Succeeded = false },
            "error-on-success" => result with { ErrorCode = "untrusted-marker" },
            "missing" => result with { Outputs = [output] },
            "duplicate" => result with { Outputs = [output, output] },
            "unknown" => result with { Outputs = [output with { Key = "unknown" }, result.Outputs[1]] },
            "kind" => result with { Outputs = [output with { Kind = ArtimationScriptOutputKinds.Json }, result.Outputs[1]] },
            "file" => result with { Outputs = [output with { FileName = "untrusted-marker.csv" }, result.Outputs[1]] },
            "type" => result with { Outputs = [output with { ContentType = "application/json" }, result.Outputs[1]] },
            "content" => result with { Outputs = [output with { Content = [1, 2] }, result.Outputs[1]] },
            "hash" => result with { Outputs = [output with { Sha256Hex = new string('f', 64) }, result.Outputs[1]] },
            "empty" => result with { Outputs = [output with { Content = [] }, result.Outputs[1]] },
            "null-content" => result with { Outputs = [output with { Content = null! }, result.Outputs[1]] },
            "typed-json" => result with { Outputs = [output, Content(result.Outputs[1], "not-json")] },
            "typed-metadata" => result with { Outputs = [output, Content(result.Outputs[1], "[]")] },
            "local-time" => result with { CompletedAtUtc = result.CompletedAtUtc.ToLocalTime() },
            "reversed-time" => result with { CompletedAtUtc = result.StartedAtUtc.AddSeconds(-1) },
            _ => throw new InvalidOperationException()
        };
        var error = Assert.Throws<ArtimationEvidenceValidationException>(
            () => ArtimationEvidenceRules.FromPowerShellRunner(result, request));
        Assert.DoesNotContain("untrusted-marker", error.Message);
    }

    [Theory]
    [InlineData("root-extra")]
    [InlineData("root-duplicate")]
    [InlineData("output-extra")]
    [InlineData("output-duplicate")]
    [InlineData("byte-count")]
    [InlineData("hash")]
    [InlineData("empty")]
    [InlineData("key-type")]
    public void Manifest_must_match_verified_bytes_without_undeclared_retention(string invalid)
    {
        var request = Request();
        var result = Result(request);
        var manifest = result.OutputManifestJson;
        manifest = invalid switch
        {
            "root-extra" => manifest.Insert(1, "\"untrusted-marker\":\"value\","),
            "root-duplicate" => manifest.Insert(1, "\"outputs\":[],"),
            "output-extra" => manifest.Replace("\"key\":", "\"untrusted-marker\":\"value\",\"key\":"),
            "output-duplicate" => manifest.Replace("\"key\":", "\"key\":\"duplicate\",\"key\":"),
            "byte-count" => manifest.Replace("\"bytes\":" + result.Outputs[0].Content.Length, "\"bytes\":1"),
            "hash" => manifest.Replace(result.Outputs[0].Sha256Hex, new string('a', 64)),
            "empty" => "{}",
            "key-type" => manifest.Replace("\"key\":\"users\"", "\"key\":1"),
            _ => throw new InvalidOperationException()
        };
        var error = Assert.Throws<ArtimationEvidenceValidationException>(
            () => ArtimationEvidenceRules.FromPowerShellRunner(
                result with { OutputManifestJson = manifest }, request));
        Assert.Equal("artimation.evidence.powershell.manifest_invalid", error.Code);
        Assert.DoesNotContain("untrusted-marker", error.Message);
    }

    [Fact]
    public void Recipe_authoring_outputs_keep_snapshot_provenance_and_are_rejected_by_production_conversion()
    {
        var request=Request();request=request with{ActorOrganizationId=request.TargetOrganizationId,AssessmentId=null,ArtimationVersionId=Guid.Empty};
        var test=new Arty.Application.Artimation.Workflow.ArtimationRecipeAuthoringTestBinding(Guid.NewGuid(),Guid.NewGuid(),request.ArtimationDefinitionId,
            request.ExecutionId,Guid.NewGuid(),request.RunnerInstanceId,request.TargetOrganizationId,Guid.NewGuid(),new('a',64),new('b',64),
            request.ConnectionId,request.ConnectionVersionId,request.ConnectionFingerprint,DateTime.UtcNow.AddMinutes(15));
        request=request with{AuthoringTest=test};var result=Result(request);
        Assert.Throws<ArtimationEvidenceValidationException>(()=>ArtimationEvidenceRules.FromPowerShellRunner(result,request));
        var payloads=ArtimationEvidenceRules.FromAuthoringTestPowerShellRunner(result,request);Assert.Equal(2,payloads.Count);
        Assert.All(payloads,payload=>{Assert.Contains("RecipeAuthoringTestPowerShell",payload.Descriptor.SourceMetadataJson);Assert.Contains(test.SnapshotId.ToString(),payload.Descriptor.SourceMetadataJson);});
    }
    private static WindowsPowerShellExecutionRequest Request()
    {
        var source = Encoding.UTF8.GetBytes("param()");
        return new(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), new string('a', 64),
            Guid.NewGuid(), Guid.NewGuid(), new string('b', 64),
            Convert.ToBase64String(source), Hash(source),
            ArtimationScriptRuntimeEngines.WindowsPowerShell51, [],
            [
                new("users", ArtimationScriptOutputKinds.File, true, "Entra_Users.csv", "text/csv"),
                new("metadata", ArtimationScriptOutputKinds.Metadata, false, null, null)
            ], [], [], [], []);
    }

    private static WindowsPowerShellExecutionResult Result(WindowsPowerShellExecutionRequest request)
    {
        WindowsPowerShellCapturedOutput[] outputs =
        [
            Output("users", ArtimationScriptOutputKinds.File, "Entra_Users.csv", "text/csv", "id,name\r\n1,Renée\r\n"),
            Output("metadata", ArtimationScriptOutputKinds.Metadata, "metadata.metadata.json", "application/json", """{"count":1}""")
        ];
        var manifest = JsonSerializer.Serialize(new
        {
            outputs = outputs.Select(x => new
            {
                key = x.Key, kind = x.Kind, fileName = x.FileName, contentType = x.ContentType,
                bytes = x.Content.LongLength, sha256 = x.Sha256Hex
            })
        });
        return new(request.ExecutionId, request.ActorOrganizationId, request.TargetOrganizationId,
            request.AssessmentId, request.ArtimationDefinitionId, request.ArtimationVersionId,
            request.RunnerInstanceId, request.TargetMachineId, request.ConnectionId,
            request.ConnectionVersionId, request.ConnectionFingerprint, request.ScriptDefinitionId,
            request.ScriptVersionId, request.ScriptPublicationFingerprint, request.ScriptContentSha256,
            request.RuntimeEngine, true, DateTime.UtcNow.AddSeconds(-1), DateTime.UtcNow,
            manifest, outputs, "untrusted-marker", "untrusted-marker", false, false, null, null,
            RunnerIdentityName: "untrusted-marker");
    }

    private static WindowsPowerShellCapturedOutput Output(
        string key, string kind, string name, string type, string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        return new(key, kind, name, type, bytes, Hash(bytes));
    }

    private static WindowsPowerShellCapturedOutput Content(WindowsPowerShellCapturedOutput output, string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        return output with { Content = bytes, Sha256Hex = Hash(bytes) };
    }

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
}
