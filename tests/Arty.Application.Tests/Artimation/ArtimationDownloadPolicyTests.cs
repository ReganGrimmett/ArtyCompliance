using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Web;
using Xunit;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationDownloadPolicyTests
{
    private const string Policy = """
        {"webDownloads":{"enabled":true,"maximumFileBytes":1048576,"allowedTypes":[{"contentType":"text/csv","extensions":[".csv"]}]}}
        """;

    [Fact]
    public void Explicit_policy_accepts_only_its_declared_file_contract()
    {
        var policy = WebRunnerDownloadRules.ParsePolicy(Policy);
        var declaration = WebRunnerDownloadRules.ParseInputs(
            """{"selector":"#export","fileName":"Entra_Users.CSV","contentType":"text/csv","maxBytes":4096}""");
        WebRunnerDownloadRules.ValidateDeclaration(policy, declaration);
        Assert.True(ArtimationGovernanceRules.IsSha256(policy.Fingerprint));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"webDownloads":{"enabled":false,"maximumFileBytes":1048576,"allowedTypes":[{"contentType":"text/csv","extensions":[".csv"]}]}}""")]
    [InlineData("""{"webDownloads":{"enabled":true,"maximumFileBytes":0,"allowedTypes":[{"contentType":"text/csv","extensions":[".csv"]}]}}""")]
    [InlineData("""{"webDownloads":{"enabled":true,"maximumFileBytes":33554433,"allowedTypes":[{"contentType":"text/csv","extensions":[".csv"]}]}}""")]
    [InlineData("""{"webDownloads":{"enabled":true,"maximumFileBytes":4096,"allowedTypes":[]}}""")]
    [InlineData("""{"webDownloads":{"enabled":true,"maximumFileBytes":4096,"allowedTypes":[{"contentType":"text/csv","extensions":["*"]}]}}""")]
    [InlineData("""{"webDownloads":{"enabled":true,"maximumFileBytes":4096,"allowedTypes":[{"contentType":"text/csv","extensions":[".csv",".csv"]}]}}""")]
    [InlineData("""{"webDownloads":{"enabled":true,"maximumFileBytes":4096,"allowedTypes":[{"contentType":"text/csv","extensions":[".csv"]}],"extra":true}}""")]
    [InlineData("""{"webDownloads":{"enabled":true,"maximumFileBytes":4096,"allowedTypes":[{"contentType":"text/csv","extensions":[".csv"]}]},"webDownloads":{"enabled":false}}""")]
    public void Missing_disabled_or_ambiguous_policy_fails_closed(string json) =>
        Assert.Throws<ArtimationValidationException>(() => WebRunnerDownloadRules.ParsePolicy(json));

    [Theory]
    [InlineData("""{"selector":"#export","fileName":"../users.csv","contentType":"text/csv","maxBytes":1}""")]
    [InlineData("""{"selector":"#export","fileName":"C:\\users.csv","contentType":"text/csv","maxBytes":1}""")]
    [InlineData("""{"selector":"#export","fileName":"users.csv ","contentType":"text/csv","maxBytes":1}""")]
    [InlineData("""{"selector":"#export","fileName":"users.csv","contentType":"text/csv","maxBytes":0}""")]
    [InlineData("""{"selector":"#export","fileName":"users.csv","contentType":"text/csv","maxBytes":33554433}""")]
    [InlineData("""{"selector":"#export","fileName":"users.csv","contentType":"text/csv","maxBytes":1,"targetOrganizationId":"untrusted"}""")]
    [InlineData("""{"selector":"#export","fileName":"users.csv","contentType":"text/csv","maxBytes":1,"maxBytes":2}""")]
    public void Invalid_or_authority_bearing_inputs_reject(string json) =>
        Assert.Throws<ArtimationValidationException>(() => WebRunnerDownloadRules.ParseInputs(json));

    [Theory]
    [InlineData("users.pdf", "text/csv", 4096)]
    [InlineData("users.csv", "application/json", 4096)]
    [InlineData("users.csv", "text/csv", 1048577)]
    public void Authored_declaration_cannot_expand_connection_policy(string name, string mime, int bytes) =>
        Assert.Throws<ArtimationValidationException>(() => WebRunnerDownloadRules.ValidateDeclaration(
            WebRunnerDownloadRules.ParsePolicy(Policy), new("#export", name, mime, bytes)));
}
