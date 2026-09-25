namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewRemediationFailureContractTests
{
    private static readonly string EndpointSource =
        ReadRepositoryFile(
            "apps",
            "arty-api",
            "Endpoints",
            "ComplianceOperationsChangeReviewEndpoints.cs")
            .Replace(
                "\r\n",
                "\n",
                StringComparison.Ordinal);

    [Fact]
    public void Endpoint_ImportsCanonicalRemediationDomainExceptions()
    {
        Assert.Contains(
            "using Arty.Api.Data.Tenant.WorkManagement;",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "using Arty.Api.Data.Tenant.Findings;",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "using Arty.Api.Data.Tenant.Poam;",
            EndpointSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void TaskDomainFailure_PreservesCanonicalStatusAndMessage()
    {
        AssertCanonicalMapping(
            "WorkManagementTenantException",
            "change-review.remediation.task.rejected");
    }

    [Fact]
    public void FindingDomainFailure_PreservesCanonicalStatusAndMessage()
    {
        AssertCanonicalMapping(
            "FindingTenantException",
            "change-review.remediation.finding.rejected");
    }

    [Fact]
    public void PoamDomainFailure_PreservesCanonicalStatusAndMessage()
    {
        AssertCanonicalMapping(
            "PoamTenantException",
            "change-review.remediation.poam.rejected");
    }

    [Fact]
    public void Executor_DoesNotConvertUnexpectedExceptionsIntoExpectedDomainRejections()
    {
        Assert.DoesNotContain(
            "catch (\n            Exception",
            EndpointSource,
            StringComparison.Ordinal);
    }

    private static void AssertCanonicalMapping(
        string exceptionType,
        string expectedCode)
    {
        var catchStart =
            EndpointSource.IndexOf(
                $"catch (\n            {exceptionType}",
                StringComparison.Ordinal);

        Assert.True(
            catchStart >= 0,
            $"Expected catch mapping for {exceptionType}.");

        var nextCatch =
            EndpointSource.IndexOf(
                "        catch (",
                catchStart + 1,
                StringComparison.Ordinal);

        var classStart =
            EndpointSource.IndexOf(
                "    private sealed class\n        VerifiedCurrentSecurityContext",
                catchStart,
                StringComparison.Ordinal);

        var end =
            nextCatch >= 0
                ? nextCatch
                : classStart;

        Assert.True(
            end > catchStart,
            $"Could not isolate catch mapping for {exceptionType}.");

        var block =
            EndpointSource[
                catchStart..end];

        Assert.Contains(
            "exception.Message",
            block,
            StringComparison.Ordinal);

        Assert.Contains(
            "exception.StatusCode",
            block,
            StringComparison.Ordinal);

        Assert.Contains(
            expectedCode,
            block,
            StringComparison.Ordinal);

        Assert.Contains(
            "Results.Json(",
            block,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] parts)
    {
        var root =
            FindRepositoryRoot();

        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    root
                }
                .Concat(
                    parts)
                .ToArray()));
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                File.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps",
                        "arty-api",
                        "Arty.Api.csproj")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Arty repository root could not be located.");
    }
}