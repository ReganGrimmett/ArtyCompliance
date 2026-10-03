namespace Arty.Api.Tests.Artimation;

// Structural regression checks are deliberately separate from the required
// relational integration tests. These are not proof of a deployed migration.
public sealed class ArtimationHumanReviewPersistenceContractTests
{
    [Fact]
    public void Review_model_and_history_guards_are_called_by_existing_hooks()
    {
        Assert.Contains("modelBuilder.ConfigureArtimationHumanReviewPersistence();",
            Read("apps/arty-api/Data/Tenant/ArtimationOrchestrationModelConfiguration.cs"));
        Assert.Contains("EnforceArtimationHumanReviewHistoryInvariants();",
            Read("apps/arty-api/Data/Tenant/TenantDbContext.ArtimationOrchestrationHistory.cs"));
        var history = Read("apps/arty-api/Data/Tenant/TenantDbContext.ArtimationHumanReviews.cs");
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(
            history, "EntityState.Modified or EntityState.Deleted").Count);
        Assert.Contains("ArtimationHumanReviewRecords.Validate(entry.Entity);", history);
    }

    [Fact]
    public void Review_schema_has_unique_disposition_and_target_bound_foreign_keys()
    {
        var source = Read("apps/arty-api/Data/Tenant/ArtimationHumanReviewModelConfiguration.cs");
        Assert.Contains("entity.HasIndex(value => value.RequestId).IsUnique();", source);
        Assert.Contains("value.TargetOrganizationId, value.JobId, value.RequestId, value.RequestFingerprint", source);
        Assert.Contains("value.JobId, value.AttemptId", source);
        Assert.Contains("value.TargetOrganizationId, value.JobId, value.ExecutionId", source);
        Assert.Contains("DeleteBehavior.Restrict", source);
        Assert.Contains("ck_artimation_human_review_decision_kind", source);
    }

    [Fact]
    public void New_permission_migration_does_not_expand_roles_or_modify_historical_backfill()
    {
        var migration = Read("apps/arty-api/Migrations/20261002180000_Step241D5HumanReviewPermissions.cs");
        Assert.Contains("'artimation.human-review.view'", migration);
        Assert.Contains("'artimation.human-review.continue'", migration);
        Assert.Contains("'artimation.human-review.reject'", migration);
        Assert.DoesNotContain("INSERT INTO role_permissions", migration);
        Assert.DoesNotContain("DELETE FROM role_permissions", migration);
        Assert.DoesNotContain("DELETE FROM permissions", migration);
        var previous = Read("apps/arty-api/Migrations/20261001193000_Step241C3ArtimationGranularPermissionBackfill.cs");
        Assert.DoesNotContain("artimation.human-review.", previous);
    }

    private static string Read(string relative)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ArtyCompliance.sln")))
                return File.ReadAllText(Path.Combine(directory.FullName,
                    relative.Replace('/', Path.DirectorySeparatorChar)));
            directory = directory.Parent;
        }
        throw new InvalidOperationException("Repository root could not be resolved.");
    }
}
