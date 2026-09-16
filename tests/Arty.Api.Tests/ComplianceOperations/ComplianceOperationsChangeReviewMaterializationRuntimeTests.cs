using Arty.Api.Data.Tenant.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewMaterializationRuntimeTests
{
    [Theory]
    [InlineData("40001")]
    [InlineData("40P01")]
    public void RetryRulesRecognizeSerializableConflicts(
        string sqlState)
    {
        Assert.True(
            ComplianceChangeReviewMaterializationRetryRules
                .IsRetryableSqlState(
                    sqlState));
    }

    [Theory]
    [InlineData("23505")]
    [InlineData("23503")]
    [InlineData("22001")]
    [InlineData("")]
    public void RetryRulesRejectUnrelatedSqlStates(
        string sqlState)
    {
        Assert.False(
            ComplianceChangeReviewMaterializationRetryRules
                .IsRetryableSqlState(
                    sqlState));
    }

    [Fact]
    public void WorkerDefaultsRemainInsideGovernedBounds()
    {
        var options =
            new ComplianceOperationsChangeReviewMaterializationWorkerOptions();

        Assert.True(
            options.Enabled);

        Assert.InRange(
            options.IntervalSeconds,
            5,
            3600);

        Assert.InRange(
            options.BatchSize,
            1,
            1000);
    }

    [Fact]
    public void SerializableRetryCountIsBounded()
    {
        Assert.Equal(
            3,
            ComplianceChangeReviewMaterializationRetryRules
                .MaximumAttempts);
    }
}