using System.Text.Json;
using System.Text.Json.Nodes;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Xunit;
using static Arty.Application.Tests.Artimation.ArtimationSchedulingTestSupport;
namespace Arty.Application.Tests.Artimation;
public sealed class ArtimationRecipeTestCaptureTests
{
    private static ArtimationRecipeAuthoringTestBinding Purpose()=>new(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),new('a',64),new('b',64),Guid.NewGuid(),Guid.NewGuid(),new('c',64),DateTime.UtcNow.AddMinutes(2));
    private static JsonObject File()=>new(){["fileName"]="capture.png",["contentType"]="image/png",["bytes"]=10,["sha256"]=new string('d',64)};
    [Fact]
    public void Scheduler_accepts_private_capture_only_in_its_explicit_saved_test_context()
    {
        var purpose=Purpose();var file=ArtimationRecipeTestCaptureRules.Attach(File(),purpose,Guid.NewGuid(),"file",10,new('d',64),Start);
        var model=ArtimationSchedulingModel.Create(Compiled(["""{"id":"root","type":"action","actionType":"browser.screenshot","actionVersion":1}"""],outputs:"""[{"name":"evidence","type":"screenshot","source":"root.file"}]""",runner:"Web"));
        var proposal=Assert.Single(Decide(model).Actions);var observation=Complete(proposal,new JsonObject{["file"]=file}.ToJsonString());
        Assert.Equal("Succeeded",ArtimationWorkflowScheduler.PlanNext(model,"{}",[observation],Start,Start.AddSeconds(10),purpose).State);
        Assert.Throws<ArtimationValidationException>(()=>Decide(model,[observation]));
        Assert.Throws<ArtimationValidationException>(()=>ArtimationWorkflowScheduler.PlanNext(model,"{}",[observation],Start,Start.AddSeconds(10),purpose with{SnapshotId=Guid.NewGuid()}));
    }
    [Theory][InlineData("payload")][InlineData("stage")][InlineData("run")][InlineData("snapshot")][InlineData("invocation")][InlineData("context")][InlineData("hash")][InlineData("malformed")]
    public void Capture_seal_rejects_foreign_context_tampering_and_production_receipts(string mutation)
    {
        var purpose=Purpose();var invocation=Guid.NewGuid();var file=ArtimationRecipeTestCaptureRules.Attach(File(),purpose,invocation,"file",10,new('d',64),Start);var metadata=file["testCapture"]!.AsObject();
        switch(mutation){case "payload":file["fileName"]="changed.png";break;case "stage":file["stageId"]=Guid.NewGuid();break;
            case "run":metadata["testRunId"]=Guid.NewGuid();break;case "snapshot":metadata["snapshotId"]=Guid.NewGuid();break;case "invocation":metadata["invocationId"]=Guid.NewGuid();break;
            case "context":metadata["contextFingerprint"]=new string('e',64);break;case "hash":metadata["sha256"]=new string('e',64);break;case "malformed":file["testCapture"]="invalid";break;}
        using var document=JsonDocument.Parse(file.ToJsonString());Assert.Throws<ArtimationValidationException>(()=>ArtimationRecipeTestCaptureRules.Require(document.RootElement,purpose,invocation));
        Assert.False(ArtimationRecipeTestCaptureRules.Matches(document.RootElement,"screenshot",purpose,"{}"));
    }
    [Fact]
    public void Production_stage_is_rejected_in_authoring_test_scheduler()
    {
        var purpose=Purpose();var file=File();file["stageId"]=Guid.NewGuid();file["receiptFingerprint"]=new string('e',64);
        var model=ArtimationSchedulingModel.Create(Compiled(["""{"id":"root","type":"action","actionType":"browser.screenshot","actionVersion":1}"""],outputs:"""[{"name":"evidence","type":"screenshot","source":"root.file"}]""",runner:"Web"));
        var observation=Complete(Assert.Single(Decide(model).Actions),new JsonObject{["file"]=file}.ToJsonString());
        Assert.Equal("Succeeded",Decide(model,[observation]).State);
        Assert.Throws<ArtimationValidationException>(()=>ArtimationWorkflowScheduler.PlanNext(model,"{}",[observation],Start,Start.AddSeconds(10),purpose));
    }
}