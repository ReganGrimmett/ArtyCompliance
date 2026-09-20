using System;
using System.IO;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsScheduledReviewRemediationCandidateReadServiceContractTests
{
    private static readonly string Root =
        FindRepositoryRoot();

    private static readonly string Source =
        Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "ComplianceOperations",
            "ComplianceOperationsScheduledReviewRemediationCandidateReadService.cs");

    [Fact]
    public void Candidate_read_requires_valid_review_and_item_identity()
    {
        Assert.Contains(
            "scheduled-review.remediation-candidates.identity-invalid",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "scheduledReviewItemId == Guid.Empty",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Candidate_read_requires_execute_and_subject_certification()
    {
        Assert.Contains(
            "P.ScheduledReviews.Execute",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".CanAccessSubject(",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"scheduled-review.security.subject-denied\"",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Candidate_read_requires_mutable_review_and_pending_item()
    {
        Assert.Contains(
            "ComplianceOperationsScheduledReviewStatuses",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Pending",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".InProgress",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsScheduledReviewItemDispositions",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"scheduled-review.remediation-candidates.item-not-pending\"",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Candidate_read_requires_item_to_belong_to_review_and_target()
    {
        Assert.Contains(
            "value.ScheduledReviewId ==",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "review.Id",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.TargetOrganizationId ==",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "item.ScopeKey",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "review.ScopeKey",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Candidate_read_exposes_only_authorized_remediation_domains()
    {
        Assert.Contains(
            "ArtyPermissions.Work.View",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Finding.View",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Poam.View",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Candidate_read_reuses_existing_open_record_queries()
    {
        Assert.Contains(
            "ComplianceOperationsChangeReviewRemediationCandidateReadService",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ListTasksAsync(",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ListFindingsAsync(",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ListPoamItemsAsync(",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Candidate_read_bounds_search_and_result_count()
    {
        Assert.Contains(
            "MaximumSearchLength =",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "200;",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "MaximumTake =",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "50;",
            Source,
            StringComparison.Ordinal);
    }

    private static string Read(
        params string[] segments) =>
        File.ReadAllText(
            Path.Combine(
                new[]
                {
                    Root
                }
                .Concat(
                    segments)
                .ToArray()));

    private static string FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "tests")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}