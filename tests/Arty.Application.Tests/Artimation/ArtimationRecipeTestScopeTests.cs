using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Xunit;
namespace Arty.Application.Tests.Artimation;
public sealed class ArtimationRecipeTestScopeTests
{
    private const string Graph = """
    {"graphVersion":2,"entryNodeId":"root","nodes":[
      {"id":"root","type":"sequence","children":["a","b","c"]},
      {"id":"a","type":"action","actionType":"browser.wait","actionVersion":1,"selector":"#a","next":["b"]},
      {"id":"b","type":"action","actionType":"browser.wait","actionVersion":1,"selector":"#b"},
      {"id":"c","type":"action","actionType":"browser.wait","actionVersion":1,"selector":"#c"}]}
    """;
    private static ArtimationRecipeDraft Draft(string graph = Graph) => new("Test",null,2,"Web","browser.service",graph,["Commercial"],["example.test"]);
    [Theory]
    [InlineData("Step","a","a")]
    [InlineData("Branch","b","b")]
    [InlineData("From","b","b,c,root")]
    [InlineData("Through","b","a,b,root")]
    [InlineData("Run",null,"a,b,c,root")]
    public void Scope_has_exact_nodes_and_never_mutates_the_source(string mode,string? node,string expected)
    {
        var source=Draft(); var result=ArtimationRecipeTestScopeRules.Build(source,mode,node);
        Assert.Equal(expected,string.Join(",",result.Scope.NodeIds)); Assert.Equal(Graph,source.RecipeJson);
        Assert.Equal(result.Compiled.Plan.Fingerprint,result.Scope.ScopedPlanFingerprint);
        Assert.Equal(64,result.Scope.Fingerprint.Length);
        if(mode!="Run")Assert.NotEqual(result.Scope.SourcePlanFingerprint,result.Scope.ScopedPlanFingerprint);
        Assert.Equal(result.Scope.Fingerprint,ArtimationRecipeTestScopeRules.Build(source,mode,node).Scope.Fingerprint);
    }
    [Theory]
    [InlineData("Other","a")][InlineData("Step","missing")][InlineData("Step","root")]
    [InlineData("Run","a")][InlineData("From","root")][InlineData("Through","root")]
    public void Invalid_scope_cannot_silently_expand_to_a_full_run(string mode,string? node) =>
        Assert.Throws<ArtimationValidationException>(()=>ArtimationRecipeTestScopeRules.Build(Draft(),mode,node));
    [Fact]
    public void Branch_keeps_both_control_paths_but_excludes_unrelated_sequence_siblings()
    {
        var graph="""
        {"graphVersion":2,"entryNodeId":"root","variables":[{"name":"choose","type":"boolean","required":true}],"nodes":[
          {"id":"root","type":"sequence","children":["condition","after"]},
          {"id":"condition","type":"condition","expression":"variables.choose == true","trueNode":"yes","falseNode":"no"},
          {"id":"yes","type":"action","actionType":"browser.wait","actionVersion":1,"selector":"#yes"},
          {"id":"no","type":"action","actionType":"browser.wait","actionVersion":1,"selector":"#no"},
          {"id":"after","type":"action","actionType":"browser.wait","actionVersion":1,"selector":"#after"}]}
        """;
        var result=ArtimationRecipeTestScopeRules.Build(Draft(graph),"Branch","condition");
        Assert.Equal(new[]{"condition","no","yes"},result.Scope.NodeIds);
        Assert.Throws<ArtimationValidationException>(()=>ArtimationRecipeTestScopeRules.Build(Draft(graph),"From","yes"));
    }
    [Fact]
    public void Scope_seal_distinguishes_same_nodes_with_different_test_purposes()
    {
        var step=ArtimationRecipeTestScopeRules.Build(Draft(),"Step","b");
        var branch=ArtimationRecipeTestScopeRules.Build(Draft(),"Branch","b");
        Assert.Equal(step.Scope.NodeIds,branch.Scope.NodeIds);Assert.NotEqual(step.Scope.Fingerprint,branch.Scope.Fingerprint);
    }
    [Fact]
    public void Legacy_opaque_recipes_are_not_inferred_as_typed_scoped_tests() =>
        Assert.Throws<ArtimationValidationException>(()=>ArtimationRecipeTestScopeRules.Build(Draft() with {SchemaVersion=1,RecipeJson="{}"},"Run",null));
}
