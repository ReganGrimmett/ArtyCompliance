namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewPoisonPillContractTests
{
    [Fact]
    public void Classification_lineage_failures_have_a_typed_failure_boundary()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsClassificationChangeContracts.cs");

        Assert.Contains(
            "STEP240OBR33CR3D_CLASSIFICATION_LINEAGE_FAILURE",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "public sealed class ComplianceOperationsClassificationLineageException",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "classification-lineage-invalid",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "classification-history-not-found",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "classification-history-mismatch",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Materializer_quarantines_only_typed_classification_poison_pills()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewMaterializationService.cs");

        Assert.Contains(
            "STEP240OBR33CR3D_POISON_PILL_ISOLATION",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "catch (\n                ComplianceOperationsClassificationLineageException",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "MarkDeterministicFailureAsync(",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "catch (InvalidOperationException",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Deterministic_poison_pill_is_persisted_as_failed_not_suppressed()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewMaterializationService.cs");

        var helperStart =
            source.IndexOf(
                "private static async Task MarkDeterministicFailureAsync(",
                StringComparison.Ordinal);

        var nextMethod =
            source.IndexOf(
                "private async Task<MaterializeOneResult>\n        MaterializeOneAsync(",
                helperStart,
                StringComparison.Ordinal);

        Assert.True(
            helperStart >= 0 &&
            nextMethod > helperStart);

        var helper =
            source[
                helperStart..
                nextMethod];

        Assert.Contains(
            ".Pending",
            helper,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Failed",
            helper,
            StringComparison.Ordinal);

        Assert.Contains(
            "ProcessingFailureCode",
            helper,
            StringComparison.Ordinal);

        Assert.Contains(
            "ProcessedAtUtc",
            helper,
            StringComparison.Ordinal);

        Assert.Contains(
            "ConcurrencyToken",
            helper,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            ".Suppressed",
            helper,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Existing_manual_sync_and_periodic_worker_paths_both_use_the_hardened_materializer()
    {
        var endpoint =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsSourceEndpoints.cs");

        Assert.Contains(
            ".ProcessPendingForSyncRunsAsync(",
            endpoint,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ProcessPendingAsync(",
            endpoint,
            StringComparison.Ordinal);

        var worker =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewMaterializationWorker.cs");

        Assert.Contains(
            ".ProcessPendingAsync(",
            worker,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] parts)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate =
                Path.Combine(
                    new[]
                    {
                        directory.FullName
                    }
                    .Concat(parts)
                    .ToArray());

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            $"Repository file '{string.Join("/", parts)}' was not found.");
    }
}