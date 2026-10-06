using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Arty.Application.Artimation.Workflow;
using Xunit;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationRecordingContractTests
{
    [Fact]
    public void Recorded_actions_compile_into_existing_graph_with_variable_bound_form_inputs()
    {
        var context = Context();
        var session = new ArtimationVisualRecordingSession(context);
        var navigate = Action(1, "browser.navigate", """{"url":"https://portal.example.test/report"}""");
        var first = session.Append(context, session.ConcurrencyToken, navigate);
        Assert.Equal(first, session.Append(context, Guid.NewGuid(), navigate));
        session.Append(context, session.ConcurrencyToken,
            Action(2, "browser.fill", """{"selector":"#search","value":{"$ref":"variables.search"}}"""));
        session.Append(context, session.ConcurrencyToken, Action(3, "browser.click", """{"selector":"#export"}"""));
        var graph = session.StopAndCompile(context, session.ConcurrencyToken);
        using var parsed = JsonDocument.Parse(graph);
        Assert.Equal("search", parsed.RootElement.GetProperty("variables")[0].GetProperty("name").GetString());
        var compiled = ArtimationWorkflowCompiler.CompileForPublication(ArtimationWorkflowSchemaVersions.Graph,
            graph, ArtimationRunnerTypes.Web, context.ServiceType);
        var now = DateTime.UtcNow;
        var firstScheduled = Assert.Single(ArtimationWorkflowScheduler.PlanNext(
            ArtimationSchedulingModel.Create(compiled.Plan), """{"search":"resolved only at execution"}""", [], now, now).Actions);
        Assert.Equal("browser.navigate", firstScheduled.ActionType);
        Assert.DoesNotContain("resolved only at execution", graph);
        Assert.Throws<ArtimationValidationException>(() =>
            session.Append(context, session.ConcurrencyToken, Action(4, "browser.click", """{"selector":"#other"}""")));
    }

    [Fact]
    public void Semantic_recording_round_trips_human_intent_without_persisting_locators()
    {
        var context = Context();
        var session = new ArtimationVisualRecordingSession(context);
        session.Append(context, session.ConcurrencyToken,
            Action(1, "browser.navigate", """{"destination":"https://portal.example.test/report"}""", 2));
        session.Append(context, session.ConcurrencyToken,
            Action(2, "browser.click", """{"target":"Conditional Access"}""", 3));
        session.Append(context, session.ConcurrencyToken,
            Action(3, "browser.fill", """{"field":"Policy name","value":{"$ref":"variables.policyName"}}""", 3));
        session.Append(context, session.ConcurrencyToken,
            Action(4, "browser.wait", """{"target":"Require multifactor authentication"}""", 3));

        var graph = session.StopAndCompile(context, session.ConcurrencyToken);
        using var document = JsonDocument.Parse(graph);
        var actions = document.RootElement.GetProperty("nodes").EnumerateArray()
            .Where(node => node.GetProperty("type").GetString() == "action").ToArray();

        Assert.Equal([2, 3, 3, 3], actions.Select(node => node.GetProperty("actionVersion").GetInt32()).ToArray());
        Assert.Equal("Conditional Access", actions[1].GetProperty("target").GetString());
        Assert.Equal("Policy name", actions[2].GetProperty("field").GetString());
        Assert.DoesNotContain(actions.SelectMany(node => node.EnumerateObject()), property =>
            property.Name is "selector" or "frameSelector" or "contextSelectors" or "xpath" or "locator");
    }

    [Theory]
    [InlineData("target")]
    [InlineData("actor")]
    [InlineData("owner")]
    [InlineData("recipe")]
    [InlineData("draft")]
    [InlineData("session")]
    [InlineData("user")]
    [InlineData("connection")]
    [InlineData("connection-version")]
    [InlineData("connection-hash")]
    [InlineData("hosts")]
    [InlineData("service")]
    [InlineData("cloud")]
    public void Changed_session_context_never_changes_recording_authority(string mutation)
    {
        var original = Context();
        var session = new ArtimationVisualRecordingSession(original);
        var changed = mutation switch
        {
            "target" => original with { TargetOrganizationId = Guid.NewGuid() },
            "actor" => original with { ActorOrganizationId = Guid.NewGuid() },
            "owner" => original with { RecipeOwnerOrganizationId = Guid.NewGuid() },
            "recipe" => original with { RecipeDefinitionId = Guid.NewGuid() },
            "draft" => original with { DraftConcurrencyToken = Guid.NewGuid() },
            "session" => original with { SessionId = Guid.NewGuid() },
            "user" => original with { ActorUserId = Guid.NewGuid() },
            "connection" => original with { ConnectionId = Guid.NewGuid() },
            "connection-version" => original with { ConnectionVersionId = Guid.NewGuid() },
            "connection-hash" => original with { ConnectionFingerprint = new('b', 64) },
            "hosts" => original with { AllowedHosts = ["other.example.test"] },
            "service" => original with { ServiceType = "entra" },
            "cloud" => original with { CloudEnvironment = "GCC" },
            _ => throw new InvalidOperationException()
        };
        Assert.Throws<ArtimationValidationException>(() =>
            session.Append(changed, session.ConcurrencyToken, Action(1, "browser.click", """{"selector":"#go"}""")));
    }

    [Theory]
    [InlineData("browser.fill", """{"selector":"#password","value":"never-record-this"}""")]
    [InlineData("browser.fill", """{"selector":"#password","value":{"$ref":"connection.secret"}}""")]
    [InlineData("browser.fill", """{"selector":"#password","value":{"$ref":"variables.name","extra":"never-record-this"}}""")]
    [InlineData("browser.fill", """{"selector":"#password","value":{"$ref":"variables.name.password"}}""")]
    [InlineData("browser.click", """{"selector":"#go","targetOrganizationId":"untrusted"}""")]
    [InlineData("browser.click", """{"selector":"#one","selector":"#two"}""")]
    [InlineData("browser.navigate", """{"url":"https://denied.example.test/report"}""")]
    [InlineData("browser.navigate", """{"url":"https://portal.example.test/report?access_token=never-record-this"}""")]
    [InlineData("browser.navigate", """{"url":"https://portal.example.test/report?%74oken=never-record-this"}""")]
    [InlineData("browser.navigate", """{"url":"https://user:never-record-this@portal.example.test/report"}""")]
    [InlineData("browser.navigate", """{"url":"http://portal.example.test/report"}""")]
    [InlineData("browser.navigate", """{"url":"file:///C:/report"}""")]
    [InlineData("browser.keyboard", """{"selector":"#go","key":"RunCommand"}""")]
    [InlineData("browser.wait-state", """{"selector":"#go","state":"forever"}""")]
    [InlineData("browser.select-option", """{"selector":"#option","value":"Bearer never-record-this"}""")]
    [InlineData("browser.click", """{"selector":"#password=never-record-this"}""")]
    [InlineData("browser.navigate", """{"url":"https://portal.example.test/report?client%5Fsecret=never-record-this"}""")]
    [InlineData("browser.download", """{"selector":"#go"}""")]
    [InlineData("script.powershell", """{"script":"untrusted"}""")]
    public void Unsafe_recorded_inputs_are_rejected_without_echoing_values(string type, string inputs)
    {
        var context = Context();
        var session = new ArtimationVisualRecordingSession(context);
        var error = Assert.Throws<ArtimationValidationException>(() =>
            session.Append(context, session.ConcurrencyToken, Action(1, type, inputs)));
        Assert.DoesNotContain("never-record-this", error.Message);
    }

    [Fact]
    public void Changed_duplicate_sequence_and_stale_token_cannot_mutate_recording()
    {
        var context = Context();
        var session = new ArtimationVisualRecordingSession(context);
        var oldToken = session.ConcurrencyToken;
        var first = Action(1, "browser.click", """{"selector":"#go"}""");
        session.Append(context, oldToken, first);
        Assert.Throws<ArtimationValidationException>(() =>
            session.Append(context, session.ConcurrencyToken, first with { InputsJson = """{"selector":"#other"}""" }));
        Assert.Throws<ArtimationValidationException>(() =>
            session.Append(context, oldToken, Action(2, "browser.click", """{"selector":"#next"}""")));
        Assert.Throws<ArtimationValidationException>(() =>
            session.Append(context, session.ConcurrencyToken, Action(3, "browser.click", """{"selector":"#next"}""")));
    }

    [Fact]
    public void Recording_is_bounded_and_cannot_store_more_than_two_hundred_actions()
    {
        var context = Context();
        var session = new ArtimationVisualRecordingSession(context);
        for (var index = 1; index <= 200; index++)
            session.Append(context, session.ConcurrencyToken, Action(index, "browser.click", """{"selector":"#go"}"""));
        Assert.Throws<ArtimationValidationException>(() =>
            session.Append(context, session.ConcurrencyToken, Action(201, "browser.click", """{"selector":"#go"}""")));
    }

    [Fact]
    public void Expired_session_rejects_events_and_graph_completion()
    {
        var context = Context();
        var clock = new Clock(context.CreatedAtUtc);
        var session = new ArtimationVisualRecordingSession(context, clock);
        session.Append(context, session.ConcurrencyToken, Action(1, "browser.click", """{"selector":"#go"}"""));
        clock.Now = context.ExpiresAtUtc;
        Assert.Throws<ArtimationValidationException>(() =>
            session.Append(context, session.ConcurrencyToken, Action(2, "browser.click", """{"selector":"#go"}""")));
        Assert.Throws<ArtimationValidationException>(() => session.StopAndCompile(context, session.ConcurrencyToken));
    }

    [Fact]
    public void Caller_cannot_mutate_the_session_host_allowlist_after_admission()
    {
        var context = Context();
        var hosts = new[] { "portal.example.test" };
        context = context with { AllowedHosts = hosts };
        var session = new ArtimationVisualRecordingSession(context);
        hosts[0] = "denied.example.test";
        Assert.Throws<ArtimationValidationException>(() =>
            session.Append(context, session.ConcurrencyToken,
                Action(1, "browser.navigate", """{"url":"https://denied.example.test/report"}""")));
    }

    private static ArtimationRecordedAction Action(int sequence, string type, string inputs, int version = 1) =>
        new(Guid.NewGuid(), sequence, type, inputs, version);
    private static ArtimationRecordingContext Context()
    {
        var owner = Guid.NewGuid();
        var now = DateTime.UtcNow;
        return new(Guid.NewGuid(), Guid.NewGuid(), owner, owner, owner, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), new('a', 64), "portal", "Commercial",
            ["portal.example.test"], now, now.AddMinutes(10));
    }
    private sealed class Clock(DateTime now) : TimeProvider
    {
        public DateTime Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => new(Now);
    }
}
