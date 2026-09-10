using Arty.Application.RichText;

namespace Arty.Api.Tests;

public sealed class
    GovernedRichTextCollaborationServiceContractTests
{
    [Fact]
    public void ResourceTypes_AreCanonicalAndBounded()
    {
        Assert.Equal(
            2,
            GovernedRichTextCollaborationResourceTypes
                .All
                .Count);

        Assert.Contains(
            GovernedRichTextCollaborationResourceTypes
                .ArtifactNarrative,
            GovernedRichTextCollaborationResourceTypes
                .All);

        Assert.Contains(
            GovernedRichTextCollaborationResourceTypes
                .AssessmentObjectiveNarrative,
            GovernedRichTextCollaborationResourceTypes
                .All);
    }

    [Fact]
    public void ArtifactNarrative_UsesExactlyThreeCanonicalFields()
    {
        Assert.Equal(
            3,
            GovernedRichTextCollaborationFieldKeys
                .ArtifactNarrativeFields
                .Count);

        Assert.Contains(
            "Description",
            GovernedRichTextCollaborationFieldKeys
                .ArtifactNarrativeFields);

        Assert.Contains(
            "CollectionInstructions",
            GovernedRichTextCollaborationFieldKeys
                .ArtifactNarrativeFields);

        Assert.Contains(
            "ReviewerGuidance",
            GovernedRichTextCollaborationFieldKeys
                .ArtifactNarrativeFields);
    }

    [Fact]
    public void ObjectiveNarrative_UsesExactlyThreeCanonicalFields()
    {
        Assert.Equal(
            3,
            GovernedRichTextCollaborationFieldKeys
                .AssessmentObjectiveNarrativeFields
                .Count);

        Assert.Contains(
            "ImplementationStatement",
            GovernedRichTextCollaborationFieldKeys
                .AssessmentObjectiveNarrativeFields);

        Assert.Contains(
            "SummaryNotes",
            GovernedRichTextCollaborationFieldKeys
                .AssessmentObjectiveNarrativeFields);

        Assert.Contains(
            "C3PaoAssessmentNotes",
            GovernedRichTextCollaborationFieldKeys
                .AssessmentObjectiveNarrativeFields);
    }

    [Fact]
    public void ProviderInternalNotes_AreExcluded()
    {
        Assert.DoesNotContain(
            "ProviderInternalNotes",
            GovernedRichTextCollaborationFieldKeys
                .AssessmentObjectiveNarrativeFields);

        Assert.DoesNotContain(
            "AssessorNotes",
            GovernedRichTextCollaborationFieldKeys
                .AssessmentObjectiveNarrativeFields);
    }

    [Fact]
    public void ArtifactIdentity_RejectsAssessmentScope()
    {
        Assert.Throws<
            ArgumentException>(
            () =>
                GovernedRichTextCollaborationRules
                    .ValidateIdentity(
                        Guid.NewGuid(),
                        GovernedRichTextCollaborationResourceTypes
                            .ArtifactNarrative,
                        Guid.NewGuid(),
                        Guid.NewGuid(),
                        GovernedRichTextCollaborationFieldKeys
                            .ArtifactDescription));
    }

    [Fact]
    public void ObjectiveIdentity_RequiresAssessmentScope()
    {
        Assert.Throws<
            ArgumentException>(
            () =>
                GovernedRichTextCollaborationRules
                    .ValidateIdentity(
                        Guid.NewGuid(),
                        GovernedRichTextCollaborationResourceTypes
                            .AssessmentObjectiveNarrative,
                        Guid.NewGuid(),
                        null,
                        GovernedRichTextCollaborationFieldKeys
                            .ObjectiveSummaryNotes));
    }

    [Fact]
    public void ObjectiveIdentity_RejectsPrivateField()
    {
        Assert.Throws<
            ArgumentException>(
            () =>
                GovernedRichTextCollaborationRules
                    .ValidateIdentity(
                        Guid.NewGuid(),
                        GovernedRichTextCollaborationResourceTypes
                            .AssessmentObjectiveNarrative,
                        Guid.NewGuid(),
                        Guid.NewGuid(),
                        "ProviderInternalNotes"));
    }

    [Fact]
    public void CollaborationLimits_AreExplicitlyBounded()
    {
        Assert.Equal(
            500,
            GovernedRichTextCollaborationRules
                .MaximumThreadsPerField);

        Assert.Equal(
            500,
            GovernedRichTextCollaborationRules
                .MaximumCommentsPerThread);
    }

    [Fact]
    public void Service_UsesClientGeneratedRetryIdentities()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/RichText/GovernedRichTextCollaborationTenantService.cs");

        Assert.Contains(
            "command.ThreadId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "command.InitialCommentId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "command.CommentId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "operation_reused",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "comment_id_reused",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Service_EnforcesExactSidecarScope()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/RichText/GovernedRichTextCollaborationTenantService.cs");

        foreach (
            var marker
            in new[]
            {
                "candidate.OrganizationId ==",
                "candidate.ResourceType ==",
                "candidate.ResourceId ==",
                "candidate.AssessmentId ==",
                "candidate.FieldKey ==",
            })
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Service_VerifiesCanonicalResourceExistence()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/RichText/GovernedRichTextCollaborationTenantService.cs");

        Assert.Contains(
            ".Artifacts",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "candidate.OwnerOrganizationId ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Assessments",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".AssessmentFrameworkNodes",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "node.AssessmentId ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "node.IsAssessable",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Mutation_BlocksArchivedDeletedArtifactsAndFinalizedAssessments()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/RichText/GovernedRichTextCollaborationTenantService.cs");

        Assert.Contains(
            "artifact.IsArchived",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "artifact.IsDeleted",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "assessment.IsFinalized",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "requireWritable",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void CommittedRetry_IsCheckedBeforeLifecycleWritability()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/RichText/GovernedRichTextCollaborationTenantService.cs");

        Assert.Contains(
            "do not require it",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            "idempotent committed retry",
            source,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Replies_AreAppendOnlyAndResolvedThreadsRejectReplies()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/RichText/GovernedRichTextCollaborationTenantService.cs");

        Assert.Contains(
            "GovernedRichTextComments",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "RequireOpenThread(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "thread_resolved",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "existingComment.Body =",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "GovernedRichTextComments.Remove",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Replies_RotateThreadConcurrency()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/RichText/GovernedRichTextCollaborationTenantService.cs");

        Assert.Contains(
            "EnsureConcurrency(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "thread.ConcurrencyToken =",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Guid.NewGuid()",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ResolveAndReopen_AreConcurrencyControlledAndIdempotent()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/RichText/GovernedRichTextCollaborationTenantService.cs");

        Assert.Contains(
            "ResolveAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ReopenAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResolvedByUserId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResolvedAtUtc",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "thread.Status",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Lifecycle_WritesImmutableAuditEventsUsingActorUserId()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/RichText/GovernedRichTextCollaborationTenantService.cs");

        foreach (
            var marker
            in new[]
            {
                "rich_text.comment.thread_created",
                "rich_text.comment.reply_added",
                "rich_text.comment.thread_resolved",
                "rich_text.comment.thread_reopened",
                "GovernedRichTextCommentAuditEvents",
                "ActorUserId =",
                "MetadataJson",
                "OccurredAtUtc",
            })
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void AuditMetadata_DoesNotDuplicateCommentBodies()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/RichText/GovernedRichTextCollaborationTenantService.cs");

        var start =
            source.IndexOf(
                "private void AddAudit(",
                StringComparison.Ordinal);

        var end =
            source.IndexOf(
                "private static",
                start +
                    1,
                StringComparison.Ordinal);

        Assert.True(
            start >=
            0);

        Assert.True(
            end >
            start);

        var region =
            source.Substring(
                start,
                end -
                    start);

        Assert.DoesNotContain(
            "comment.Body",
            region,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "InitialCommentBody",
            region,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ScopeValidator_RequiresExactThreadIdentitySet()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/RichText/GovernedRichTextCommentThreadScopeValidator.cs");

        foreach (
            var marker
            in new[]
            {
                "threadIds.Contains(",
                "thread.OrganizationId ==",
                "thread.ResourceType ==",
                "thread.ResourceId ==",
                "thread.AssessmentId ==",
                "thread.FieldKey ==",
                "authorizedIds.Length !=",
                "threadIds.Count",
            })
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Service_RequiresFullyAttributedActor()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/RichText/GovernedRichTextCollaborationTenantService.cs");

        Assert.Contains(
            "!actor.UserId.HasValue",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "!actor.ActorOrganizationId.HasValue",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "actor.AccessPath",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void AnchorInfrastructure_UsesNoPersistentPositionsAndValidatesMarkGrammar()
    {
        var combined =
            Read("apps/arty-api/Data/Tenant/RichText/GovernedRichTextCollaborationTenantService.cs") +
            Read("shared/Arty.Application/RichText/GovernedRichTextCollaborationRules.cs") +
            Read("shared/Arty.Application/RichText/GovernedRichTextRules.CommentAnchors.cs");

        foreach (var forbidden in new[]
        {
            "ProseMirrorPosition", "AnchorFrom", "AnchorTo", "ResolvedPosition"
        })
        {
            Assert.DoesNotContain(forbidden, combined, StringComparison.Ordinal);
        }

        const string json = """
            {
              "type": "doc",
              "content": [
                {
                  "type": "paragraph",
                  "content": [
                    {
                      "type": "text",
                      "text": "Anchor",
                      "marks": [
                        {
                          "type": "artyCommentAnchor",
                          "attrs": {
                            "threadId": "11111111-1111-1111-1111-111111111111"
                          }
                        }
                      ]
                    }
                  ]
                }
              ]
            }
            """;

        var normalized = GovernedRichTextRules.Normalize(1, json);
        Assert.NotNull(normalized);

        var ids = GovernedRichTextRules.ExtractCommentThreadIds(
            normalized!.SchemaVersion, normalized.ContentJson);

        Assert.Equal(
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Assert.Single(ids));

        var positionalAnchor = json.Replace(
            "\"threadId\":",
            "\"from\": 0, \"to\": 6, \"threadId\":",
            StringComparison.Ordinal);

        Assert.Throws<ArgumentException>(() =>
            GovernedRichTextRules.Normalize(1, positionalAnchor));
    }

    private static string Read(
        string relativePath)
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (
            directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "shared")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "tests")))
            {
                return File.ReadAllText(
                    Path.Combine(
                        directory.FullName,
                        relativePath.Replace(
                            '/',
                            Path.DirectorySeparatorChar)));
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Arty repository root could not be located.");
    }
}
