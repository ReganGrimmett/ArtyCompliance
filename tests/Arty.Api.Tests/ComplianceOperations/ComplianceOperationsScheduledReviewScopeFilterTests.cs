using Arty.Api.Data.Tenant.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsScheduledReviewScopeFilterTests
{
    [Fact]
    public void Empty_filter_is_supported_for_every_scope()
    {
        foreach (
            var scope in
            ComplianceScheduledReviewScopeKeys.All)
        {
            Assert.Equal(
                "{}",
                ComplianceScheduledReviewScopeFilters
                    .Normalize(
                        scope,
                        "{}"));
        }
    }

    [Fact]
    public void Users_filter_is_canonicalized()
    {
        var normalized =
            ComplianceScheduledReviewScopeFilters
                .Normalize(
                    ComplianceScheduledReviewScopeKeys.Users,
                    """
                    {
                      "inactiveOnly": false,
                      "userTypes": ["Guest", "Member", "Guest"],
                      "classificationKeys": ["CUI"]
                    }
                    """);

        Assert.Equal(
            "{\"classificationKeys\":[\"CUI\"],\"userTypes\":[\"Guest\",\"Member\"]}",
            normalized);
    }

    [Fact]
    public void Unknown_property_is_rejected()
    {
        Assert.Throws<ArgumentException>(
            () =>
                ComplianceScheduledReviewScopeFilters
                    .Normalize(
                        ComplianceScheduledReviewScopeKeys.Users,
                        "{\"softwareLevel\":\"Version\"}"));
    }

    [Fact]
    public void Privileged_filter_accepts_documented_state_path_and_subject_level()
    {
        var filter =
            ComplianceScheduledReviewScopeFilters
                .Parse(
                    ComplianceScheduledReviewScopeKeys.PrivilegedAccess,
                    """
                    {
                      "subjectLevel": "User",
                      "assignmentStates": ["Active", "Eligible"],
                      "assignmentPaths": ["Direct", "GroupBased"]
                    }
                    """);

        Assert.Equal(
            "User",
            filter.PrivilegedSubjectLevel);

        Assert.Equal(
            2,
            filter.AssignmentStates.Count);

        Assert.Equal(
            2,
            filter.AssignmentPaths.Count);
    }

    [Fact]
    public void Invalid_privileged_state_is_rejected()
    {
        Assert.Throws<ArgumentException>(
            () =>
                ComplianceScheduledReviewScopeFilters
                    .Normalize(
                        ComplianceScheduledReviewScopeKeys.PrivilegedAccess,
                        "{\"assignmentStates\":[\"Expired\"]}"));
    }

    [Fact]
    public void Service_account_filter_accepts_candidate_confirmed_and_subtype()
    {
        var filter =
            ComplianceScheduledReviewScopeFilters
                .Parse(
                    ComplianceScheduledReviewScopeKeys.ServiceAccounts,
                    """
                    {
                      "detectionStatuses": ["Candidate", "Confirmed"],
                      "subtypes": ["ManagedIdentity"]
                    }
                    """);

        Assert.Equal(
            2,
            filter.DetectionStatuses.Count);

        Assert.Single(
            filter.Subtypes);
    }

    [Fact]
    public void Software_filter_accepts_version_level_and_governance_states()
    {
        var filter =
            ComplianceScheduledReviewScopeFilters
                .Parse(
                    ComplianceScheduledReviewScopeKeys.Software,
                    """
                    {
                      "softwareLevel": "Version",
                      "governanceStatuses": [
                        "ReviewRequired",
                        "Unauthorized",
                        "Exception"
                      ]
                    }
                    """);

        Assert.Equal(
            "Version",
            filter.SoftwareLevel);

        Assert.Equal(
            3,
            filter.GovernanceStatuses.Count);
    }

    [Fact]
    public void Group_filter_rejects_empty_guid()
    {
        Assert.Throws<ArgumentException>(
            () =>
                ComplianceScheduledReviewScopeFilters
                    .Normalize(
                        ComplianceScheduledReviewScopeKeys.Groups,
                        "{\"groupIds\":[\"00000000-0000-0000-0000-000000000000\"]}"));
    }
}