using Xunit;

namespace Arty.Api.Tests;

public sealed class
    GovernedRichTextCollaborationEndpointContractTests
{
    [Fact]
    public void
        Routes_AreResourceAwareAndDoNotAcceptResourceType()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "GovernedRichTextCollaborationEndpoints.cs");

        Assert.Contains(
            "/artifacts/library/{artifactId:guid}/rich-text-comments/{fieldKey}",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/execution/nodes/{assessmentNodeId:guid}/objective/rich-text-comments/{fieldKey}",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "{resourceType",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "string resourceType",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        BothResourceRoutes_EnforceTargetOrganizationBoundary()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "GovernedRichTextCollaborationEndpoints.cs");

        Assert.True(
            Count(
                source,
                ".EnforceTargetOrganizationBoundary()") >=
                2);
    }

    [Fact]
    public void
        ArtifactAuthorization_DeniesExternalAndAssessmentScopedContexts()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "RichText",
                "GovernedRichTextCollaborationEndpointAuthorizationService.cs");

        Assert.Contains(
            "current.AccessPath ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AccessPath.ExternalGrant",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "current.AssessmentId.HasValue",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "organization_scope_required",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "external_grant_forbidden",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ArtifactAuthorization_RequiresViewAndWriteCapability()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "RichText",
                "GovernedRichTextCollaborationEndpointAuthorizationService.cs");

        Assert.Contains(
            "ArtyPermissions\n                .Artifact\n                .View",
            NormalizeNewLines(
                source),
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions\n                    .Artifact\n                    .Upload",
            NormalizeNewLines(
                source),
            StringComparison.Ordinal);

        Assert.Contains(
            "current.HasPermission(",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ObjectiveAuthorization_UsesCanonicalExecutionAuthorization()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "RichText",
                "GovernedRichTextCollaborationEndpointAuthorizationService.cs");

        Assert.Contains(
            "AuthorizeObjectiveRichTextCollaborationAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "requireWrite",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "EditImplementationStatement =>",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "EditSummaryNotes =>",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "EditC3PaoAssessmentNotes =>",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Authorization_ValidatesExactCanonicalResourceAndFieldScope()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "RichText",
                "GovernedRichTextCollaborationEndpointAuthorizationService.cs");

        Assert.Contains(
            "GovernedRichTextCollaborationRules",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ValidateIdentity(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ArtifactNarrative",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".AssessmentObjectiveNarrative",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "assessmentId:\n                null",
            NormalizeNewLines(
                source),
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ArtifactActorAuthorization_PrecedesTenantResolution()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "GovernedRichTextCollaborationEndpoints.cs");

        var start =
            source.LastIndexOf(
                "ExecuteArtifactAsync(",
                StringComparison.Ordinal);

        Assert.True(
            start >= 0);

        var region =
            source[start..];

        var authorize =
            region.IndexOf(
                "AuthorizeOrganizationArtifactAsync(",
                StringComparison.Ordinal);

        var resolveTenant =
            region.IndexOf(
                "resolver.CreateAsync(",
                StringComparison.Ordinal);

        Assert.True(
            authorize >= 0);

        Assert.True(
            resolveTenant >
                authorize);
    }

    [Fact]
    public void
        ObjectiveActorBoundary_PrecedesTenantResolutionAndResourceAuthorizationPrecedesCollaboration()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "GovernedRichTextCollaborationEndpoints.cs");

        var start =
            source.LastIndexOf(
                "ExecuteAssessmentObjectiveAsync(",
                StringComparison.Ordinal);

        Assert.True(
            start >= 0);

        var region =
            source[start..];

        var prepare =
            region.IndexOf(
                "PrepareAssessmentObjectiveAsync(",
                StringComparison.Ordinal);

        var resolveTenant =
            region.IndexOf(
                "resolver.CreateAsync(",
                StringComparison.Ordinal);

        var authorizeResource =
            region.IndexOf(
                "AuthorizeAssessmentObjectiveResourceAsync(",
                StringComparison.Ordinal);

        var collaboration =
            region.IndexOf(
                "new GovernedRichTextCollaborationTenantService(",
                StringComparison.Ordinal);

        Assert.True(
            prepare >= 0);

        Assert.True(
            resolveTenant >
                prepare);

        Assert.True(
            authorizeResource >
                resolveTenant);

        Assert.True(
            collaboration >
                authorizeResource);
    }

    [Fact]
    public void
        CreateThread_ForwardsClientGeneratedRetryIdentities()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "GovernedRichTextCollaborationEndpoints.cs");

        Assert.True(
            Count(
                source,
                "request.ThreadId") >=
                2);

        Assert.True(
            Count(
                source,
                "request.InitialCommentId") >=
                2);

        Assert.Contains(
            "CreateGovernedRichTextCommentThreadCommand(",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ReplyAndStatusMutations_ForwardConcurrencyTokens()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "GovernedRichTextCollaborationEndpoints.cs");

        Assert.True(
            Count(
                source,
                "request.ExpectedConcurrencyToken") >=
                6);

        Assert.Contains(
            "AddGovernedRichTextCommentReplyCommand(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ChangeGovernedRichTextCommentThreadStatusCommand(",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Commands_PinRouteResourceIdentityAndAuthorizedActor()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "GovernedRichTextCollaborationEndpoints.cs");

        Assert.True(
            Count(
                source,
                ".ArtifactNarrative") >=
                4);

        Assert.True(
            Count(
                source,
                ".AssessmentObjectiveNarrative") >=
                4);

        Assert.True(
            Count(
                source,
                "actor)") >=
                6);

        Assert.Contains(
            "assessmentNodeId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "artifactId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "fieldKey",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ThreadRoutes_ExposeOnlyBoundedLifecycleOperations()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "GovernedRichTextCollaborationEndpoints.cs");

        foreach (
            var route
            in new[]
            {
                "\"/threads\"",
                "\"/threads/{threadId:guid}\"",
                "\"/threads/{threadId:guid}/replies\"",
                "\"/threads/{threadId:guid}/resolve\"",
                "\"/threads/{threadId:guid}/reopen\""
            })
        {
            Assert.Contains(
                route,
                source,
                StringComparison.Ordinal);
        }

        Assert.DoesNotContain(
            "MapDelete(",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "MapPut(",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ErrorTranslation_PreservesGovernedStatusAndErrorCode()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "GovernedRichTextCollaborationEndpoints.cs");

        Assert.Contains(
            "GovernedRichTextCollaborationTenantException",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "exception.Code",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "exception.StatusCode",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentExecutionTenantException",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Status400BadRequest",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Status403Forbidden",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Program_RegistersAuthorizationServiceAndMapsEndpoints()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "GovernedRichTextCollaborationEndpointAuthorizationService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "MapGovernedRichTextCollaborationEndpoints(app)",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        CollaborationSidecarEndpoints_DoNotBypassCanonicalRichTextPersistenceOrEditLease()
    {
        var endpoints =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "GovernedRichTextCollaborationEndpoints.cs");

        var objectivePersistence =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionObjectiveOperationalEndpoints.cs");

        Assert.DoesNotContain(
            "SaveChangesAsync(",
            endpoints,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "UpdateObjectiveImplementationStatementAsync(",
            endpoints,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "UpdateObjectiveSummaryNotesAsync(",
            endpoints,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "UpdateObjectiveC3PaoAssessmentNotesAsync(",
            endpoints,
            StringComparison.Ordinal);

        Assert.Contains(
            "RequireOwnedActiveAsync(",
            objectivePersistence,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        TenantService_RemainsAuthoritativeForIdempotencyConcurrencyAndAuditability()
    {
        var endpoints =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "GovernedRichTextCollaborationEndpoints.cs");

        var service =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "RichText",
                "GovernedRichTextCollaborationTenantService.cs");

        Assert.Contains(
            "new GovernedRichTextCollaborationTenantService(",
            endpoints,
            StringComparison.Ordinal);

        foreach (
            var marker
            in new[]
            {
                "operation_reused",
                "comment_id_reused",
                "EnsureConcurrency(",
                "rich_text.comment.thread_created",
                "rich_text.comment.reply_added",
                "rich_text.comment.thread_resolved",
                "rich_text.comment.thread_reopened",
                "GovernedRichTextCommentAuditEvents"
            })
        {
            Assert.Contains(
                marker,
                service,
                StringComparison.Ordinal);
        }
    }

    private static int Count(
        string source,
        string marker)
    {
        var count = 0;
        var offset = 0;

        while (
            offset <
                source.Length)
        {
            var index =
                source.IndexOf(
                    marker,
                    offset,
                    StringComparison.Ordinal);

            if (
                index <
                    0)
            {
                break;
            }

            count++;

            offset =
                index +
                marker.Length;
        }

        return count;
    }

    private static string NormalizeNewLines(
        string value) =>
        value
            .Replace(
                "\r\n",
                "\n",
                StringComparison.Ordinal)
            .Replace(
                "\r",
                "\n",
                StringComparison.Ordinal);

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        DirectoryInfo? current =
            new(
                AppContext.BaseDirectory);

        while (
            current is not null)
        {
            var candidate =
                segments.Aggregate(
                    current.FullName,
                    Path.Combine);

            if (
                File.Exists(
                    candidate)
            )
            {
                return File.ReadAllText(
                    candidate);
            }

            current =
                current.Parent;
        }

        throw new FileNotFoundException(
            "Repository source file was not found.",
            Path.Combine(
                segments));
    }
}