using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
namespace Arty.Api.Tests.Artimation;
public sealed class ArtimationNativePurposeTests
{
    internal static ArtimationRecipeAuthoringTestBinding Binding(ArtimationNativeActionRequest request)=>new(
        Guid.NewGuid(),Guid.NewGuid(),request.ArtimationDefinitionId,request.ExecutionId,request.AttemptId,request.RunnerInstanceId,
        request.TargetOrganizationId,Guid.NewGuid(),new('a',64),new('b',64),Guid.NewGuid(),Guid.NewGuid(),new('c',64),DateTime.UtcNow.AddMinutes(15));
    internal static ArtimationNativeActionRequest Request()=>new(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),
        Guid.NewGuid(),Guid.NewGuid(),null,Guid.NewGuid(),Guid.NewGuid(),"browser.wait",1,"{\"selector\":\"#field\"}",30,DateTime.UtcNow.AddSeconds(60),["portal.example.test"],[],[]);
    internal static ArtimationNativeActionRequest Authoring(ArtimationNativeActionRequest request)
    {
        request=request with{ActorOrganizationId=request.TargetOrganizationId,AssessmentId=null,ArtimationVersionId=Guid.Empty};
        return request with{AuthoringTest=Binding(request)};
    }
    [Fact]
    public void Production_wire_shape_remains_unchanged_and_cannot_use_an_empty_published_version()
    {
        var request=Request();Assert.True(ArtimationNativePurposeRules.IsValid(request));
        Assert.DoesNotContain("authoringTest",JsonSerializer.Serialize(request,new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        Assert.False(ArtimationNativePurposeRules.IsValid(request with{ArtimationVersionId=Guid.Empty}));
    }
    [Fact]
    public void Authoring_test_roundtrip_preserves_distinct_snapshot_execution_and_scope_identity()
    {
        var request=Authoring(Request());Assert.True(ArtimationNativePurposeRules.IsValid(request));
        var wire=JsonSerializer.Serialize(request,new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var recovered=JsonSerializer.Deserialize<ArtimationNativeActionRequest>(wire,new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.Equal(request.AuthoringTest,recovered.AuthoringTest);Assert.True(ArtimationNativePurposeRules.IsValid(recovered));
        Assert.Equal(Guid.Empty,recovered.ArtimationVersionId);
    }
    [Theory]
    [InlineData("published")][InlineData("actor")][InlineData("assessment")][InlineData("target")][InlineData("recipe")]
    [InlineData("execution")][InlineData("attempt")][InlineData("runner")][InlineData("snapshot")][InlineData("scope")]
    [InlineData("connection")][InlineData("user")][InlineData("expired")][InlineData("deadline")]
    public void Mixed_or_incomplete_test_authority_is_rejected(string mutation)
    {
        var request=Authoring(Request());var test=request.AuthoringTest!;
        request=mutation switch {
            "published"=>request with{ArtimationVersionId=Guid.NewGuid()},"actor"=>request with{ActorOrganizationId=Guid.NewGuid()},
            "assessment"=>request with{AssessmentId=Guid.NewGuid()},"target"=>request with{TargetOrganizationId=Guid.NewGuid()},
            "recipe"=>request with{ArtimationDefinitionId=Guid.NewGuid()},"execution"=>request with{ExecutionId=Guid.NewGuid()},
            "attempt"=>request with{AttemptId=Guid.NewGuid()},"runner"=>request with{RunnerInstanceId=Guid.NewGuid()},
            "snapshot"=>request with{AuthoringTest=test with{SnapshotId=Guid.Empty}},"scope"=>request with{AuthoringTest=test with{ScopeFingerprint="invalid"}},
            "connection"=>request with{AuthoringTest=test with{ConnectionVersionId=Guid.Empty}},"user"=>request with{AuthoringTest=test with{RequestedByUserId=Guid.Empty}},
            "expired"=>request with{AuthoringTest=test with{AdmittedNotAfterUtc=DateTime.UtcNow.AddSeconds(-1)}},
            _=>request with{NotAfterUtc=test.AdmittedNotAfterUtc.AddSeconds(1)}};
        Assert.False(ArtimationNativePurposeRules.IsValid(request));
    }
}