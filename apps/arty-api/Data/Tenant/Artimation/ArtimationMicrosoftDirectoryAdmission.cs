using System.Text.Json;
using System.Text.Json.Serialization;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;
namespace Arty.Api.Data.Tenant.Artimation;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationMicrosoftDirectoryAdmission(int SchemaVersion, Guid TargetOrganizationId,
    Guid IdentityProviderId, Guid DirectoryTenantId, string CloudEnvironment, string Issuer, string ProviderFingerprint);
public interface IArtimationConnectionOperationLease : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
}
public interface IArtimationMicrosoftDirectoryAuthority
{
    Task<ArtimationMicrosoftDirectoryAuthorityLease> AcquireDirectoryAsync(TenantDbContext db, Guid targetOrganizationId,
        Guid connectionId, ArtimationMicrosoftDirectoryAdmission? expected = null, CancellationToken cancellationToken = default);
    Task RequireDirectoryAsync(ArtimationConnectionRuntimeState state, CancellationToken cancellationToken = default);
}
public sealed class ArtimationMicrosoftDirectoryAuthorityLease : IArtimationConnectionOperationLease
{
    private readonly IArtimationConnectionAuthorityFence _fence;
    public ArtimationMicrosoftDirectoryAdmission Admission { get; }
    public bool OwnsTenantTransaction=>_fence.OwnsTenantTransaction;
    internal ArtimationMicrosoftDirectoryAuthorityLease(ArtimationMicrosoftDirectoryAdmission admission,IArtimationConnectionAuthorityFence fence)
    { Admission=admission;_fence=fence; }
    public Task CommitAsync(CancellationToken ct=default)=>_fence.CommitAsync(ct);
    public ValueTask DisposeAsync()=>_fence.DisposeAsync();
}
public static class ArtimationMicrosoftDirectoryMetadata
{
    public const string Root="interactiveMicrosoftDirectory";
    public const string ServiceType="browser.microsoft-entra";
    // Profile schema 1 is immutable. Vendor changes require a new explicit profile version.
    // Microsoft endpoint guidance: https://learn.microsoft.com/en-us/azure/azure-portal/azure-portal-safelist-urls
    private static IReadOnlyList<string> Schema1Hosts { get; } = Array.AsReadOnly(new[]{
        "entra.microsoft.com","portal.azure.com","login.microsoftonline.com","login.live.com",
        "aadcdn.msauth.net","aadcdn.msftauth.net","aadcdn.msftauthimages.net","aadcdn.msauthimages.net",
        "graph.microsoft.com","main.iam.ad.ext.azure.com","hosting.portal.azure.net","reactblade.portal.azure.net"});
    private static IReadOnlyList<string> Schema2Hosts { get; } = Array.AsReadOnly(
        Schema1Hosts.Concat(WebMicrosoftAuthenticationRules.PortalFrameHosts).ToArray());
    public const int CurrentSchemaVersion = 3;
    public static IReadOnlyList<string> ApprovedHosts { get; } = Array.AsReadOnly(
        Schema2Hosts.Concat(WebMicrosoftAuthenticationRules.SignInManagementHosts).ToArray());
    public static IReadOnlyList<string> HostsFor(int schemaVersion) => schemaVersion switch
    { 1 => Schema1Hosts, 2 => Schema2Hosts, 3 => ApprovedHosts, _ => throw Invalid() };
    private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){PropertyNameCaseInsensitive=false,UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow};
    public static string Serialize(ArtimationMicrosoftDirectoryAdmission value)
    { Require(value);return JsonSerializer.Serialize(new Dictionary<string,ArtimationMicrosoftDirectoryAdmission>{{Root,value}},Json); }
    public static ArtimationMicrosoftDirectoryAdmission? Read(string metadata)
    {
        using var document=JsonDocument.Parse(metadata);
        if(!document.RootElement.TryGetProperty(Root,out var value))return null;
        if(document.RootElement.EnumerateObject().Count()!=1 || value.ValueKind!=JsonValueKind.Object ||
            value.EnumerateObject().Select(x=>x.Name).Distinct(StringComparer.Ordinal).Count()!=value.EnumerateObject().Count())throw Invalid();
        var result=value.Deserialize<ArtimationMicrosoftDirectoryAdmission>(Json)??throw Invalid();Require(result);return result;
    }
    public static void Require(ArtimationMicrosoftDirectoryAdmission value)
    {
        if(value.SchemaVersion is not (1 or 2 or 3) || value.TargetOrganizationId==Guid.Empty || value.IdentityProviderId==Guid.Empty ||
            value.DirectoryTenantId==Guid.Empty || value.CloudEnvironment!="Commercial" ||
            value.Issuer!=$"https://login.microsoftonline.com/{value.DirectoryTenantId:D}/v2.0" ||
            !ArtimationGovernanceRules.IsSha256(value.ProviderFingerprint))throw Invalid();
    }
    public static void RequireDraft(string service,ArtimationConnectionVersionDraft draft,ArtimationMicrosoftDirectoryAdmission admission)
    {
        Require(admission);
        var hosts = HostsFor(admission.SchemaVersion);
        if(service!=ServiceType || draft.AuthenticationMode!=ArtimationAuthenticationModes.Interactive ||
            draft.CloudEnvironment!=admission.CloudEnvironment || draft.CredentialReference is not null ||
            draft.ApprovedScopes.Count!=0 || draft.ApprovedFileRoots.Count!=0 || draft.ApprovedRegistryRoots.Count!=0 ||
            draft.ApprovedHosts.Count!=hosts.Count || !hosts.All(host=>draft.ApprovedHosts.Contains(host,StringComparer.OrdinalIgnoreCase)) ||
            !draft.ApprovedHosts.Contains(WebMicrosoftAuthenticationRules.PortalHost,StringComparer.OrdinalIgnoreCase) ||
            !draft.ApprovedHosts.Contains(WebMicrosoftAuthenticationRules.AuthorityHost,StringComparer.OrdinalIgnoreCase))throw Invalid();
    }
    public static ArtimationNativeActionRequest Bind(ArtimationNativeActionRequest request,ArtimationMicrosoftDirectoryAdmission admission,
        Guid connectionId,Guid versionId,string fingerprint,DateTime notAfter)
    {
        Require(admission);if(admission.TargetOrganizationId!=request.TargetOrganizationId)throw Invalid();
        var binding=new WebMicrosoftAuthenticationBinding(request.ExecutionId,request.AttemptId,request.RunnerInstanceId,request.ActorOrganizationId,
            request.TargetOrganizationId,request.AssessmentId,request.ArtimationDefinitionId,request.ArtimationVersionId,connectionId,versionId,fingerprint,
            admission.IdentityProviderId,admission.DirectoryTenantId,admission.CloudEnvironment,notAfter,"");
        binding=binding with{BindingFingerprint=WebMicrosoftAuthenticationRules.Fingerprint(binding)};
        try { WebMicrosoftAuthenticationRules.Require(binding,request); }
        catch (WebRunnerValidationException) { throw Invalid(); }
        return request with{MicrosoftAuthentication=binding};
    }
    private static ArtimationPolicyException Invalid()=>new("artimation.connection.directory.invalid","Microsoft browser directory authority is unavailable or internally inconsistent.");
}
