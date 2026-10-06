using Arty.Api.Services.Storage;
using Arty.Application.Artifacts;
namespace Arty.Api.Tests.Artimation;
internal sealed class ArtimationRecipeTestOutputStorage(Guid target):IArtifactObjectStorageBindingSessionFactory,IArtifactObjectStorage
{
    internal Guid BindingId=Guid.NewGuid();
    internal string Fingerprint=new('b',64);
    internal Action? OnComplete;
    internal bool CorruptCompletion;
    internal int Begins,Downloads;
    private readonly Dictionary<Guid,ArtifactObjectStorageSessionRequest> sessions=[];
    public Task<ArtifactObjectStorageBindingSession> OpenCurrentAsync(Guid owner,CancellationToken ct=default)
    {Assert.Equal(target,owner);return Task.FromResult(new ArtifactObjectStorageBindingSession(owner,BindingId,Fingerprint,this));}
    public Task<ArtifactObjectStorageBindingSession> OpenRegisteredAsync(Guid owner,Guid binding,string fingerprint,CancellationToken ct=default)
    {Assert.Equal(target,owner);Assert.Equal(BindingId,binding);Assert.Equal(Fingerprint,fingerprint);return OpenCurrentAsync(owner,ct);}
    public Task<ArtifactObjectStorageSession> BeginAsync(ArtifactObjectStorageSessionRequest request,CancellationToken ct=default)
    {
        Assert.Equal(target,request.OrganizationId);Begins++;
        if(sessions.TryGetValue(request.UploadSessionId,out var prior))Assert.Equal(prior,request);
        else sessions.Add(request.UploadSessionId,request);
        return Task.FromResult(new ArtifactObjectStorageSession("synthetic-test-session-"+request.UploadSessionId.ToString("N")));
    }
    public Task<ArtifactObjectStoragePartDestination> AuthorizePartAsync(ArtifactObjectStoragePartRequest request,CancellationToken ct=default)
    {Assert.Equal(target,request.OrganizationId);return Task.FromResult(new ArtifactObjectStoragePartDestination("https://test-objects.example.test/upload",request.MaximumExpiresAtUtc!.Value,new Dictionary<string,string>()));}
    public Task<ArtifactStoredObjectInfo> CompleteAsync(ArtifactObjectStorageCompletionRequest request,CancellationToken ct=default)
    {
        var session=sessions[request.UploadSessionId];OnComplete?.Invoke();
        return Task.FromResult(new ArtifactStoredObjectInfo(session.StorageObjectKey,session.ExpectedBytes,
            CorruptCompletion?new('f',64):session.ExpectedSha256){ObjectVersion="synthetic-test-version"});
    }
    public Task<ArtifactObjectStorageDownloadAuthorization> AuthorizeDownloadAsync(ArtifactObjectStorageDownloadRequest request,CancellationToken ct=default)
    {Assert.Equal(target,request.OrganizationId);Downloads++;return Task.FromResult(new ArtifactObjectStorageDownloadAuthorization(
        "https://test-objects.example.test/download",DateTime.UtcNow.Add(request.Lifetime),new Dictionary<string,string>()));}
    public Task AbortAsync(Guid owner,Guid upload,string session,string key,CancellationToken ct=default)=>throw new NotSupportedException();
    public Task<ArtifactObjectStorageDeleteResult> DeleteAsync(ArtifactObjectStorageDeleteRequest request,CancellationToken ct=default)=>throw new NotSupportedException();
}