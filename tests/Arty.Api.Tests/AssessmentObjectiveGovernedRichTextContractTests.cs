using System.Text.RegularExpressions;

namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveGovernedRichTextContractTests
{
    [Fact]
    public void
        ImplementationStatement_UsesStructuredPersistenceFields()
    {
        var model =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentObjectiveOperationalModels.cs");

        Assert.Contains(
            "ImplementationStatementSchemaVersion",
            model);

        Assert.Contains(
            "ImplementationStatementJson",
            model);
    }

    [Fact]
    public void ImplementationStatement_ApiContractUsesGovernedDocument()
    {
        var nullability = new System.Reflection.NullabilityInfoContext();

        foreach (var contractType in new[]
        {
            typeof(Arty.Api.Data.Tenant.Execution.AssessmentObjectiveOperationalWorkspaceResult),
            typeof(Arty.Api.Data.Tenant.Execution.UpdateAssessmentObjectiveImplementationStatementRequest)
        })
        {
            var property = contractType.GetProperty("ImplementationStatement");

            Assert.NotNull(property);
            Assert.Equal(
                typeof(Arty.Api.Data.Tenant.Execution.AssessmentObjectiveRichTextDocument),
                property!.PropertyType);
            Assert.Equal(
                System.Reflection.NullabilityState.Nullable,
                nullability.Create(property).ReadState);
        }
    }

    [Fact]
    public void
        ImplementationStatement_WriteUsesServerRichTextNormalization()
    {
        var service =
            Compact(
                ReadRepositoryFile(
                    "apps",
                    "arty-api",
                    "Data",
                    "Tenant",
                    "Execution",
                    "AssessmentExecutionObjectiveOperationalTenantService.cs"));

        Assert.Contains(
            "NormalizeRichText( request .ImplementationStatement)",
            service);

        Assert.Contains(
            "ImplementationStatementSchemaVersion",
            service);

        Assert.Contains(
            "ImplementationStatementJson",
            service);

        Assert.Contains(
            "state.ImplementationStatement = null;",
            service);
    }

    [Fact]
    public void
        LegacyImplementationStatement_IsProjectedWithoutReadSideRewrite()
    {
        var service =
            Compact(
                ReadRepositoryFile(
                    "apps",
                    "arty-api",
                    "Data",
                    "Tenant",
                    "Execution",
                    "AssessmentExecutionObjectiveOperationalTenantService.cs"));

        Assert.Contains(
            "ToImplementationRichTextContract(",
            service);

        Assert.Contains(
            ".FromPlainText(",
            service);

        Assert.Contains(
            "ImplementationStatementSchemaVersion = null",
            service);

        Assert.Contains(
            "ImplementationStatementJson = null",
            service);
    }

    [Fact]
    public void
        AuditSnapshotContainsStructuredImplementationContent()
    {
        var service =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveOperationalTenantService.cs");

        Assert.Contains(
            ".ImplementationStatementSchemaVersion",
            service);

        Assert.Contains(
            ".ImplementationStatementJson",
            service);
    }

    private static string Compact(
        string value) =>
        Regex.Replace(
            value,
            @"\s+",
            " ");

    private static string ReadRepositoryFile(
        params string[] pathParts)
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
                        "shared")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "tests")))
            {
                var path =
                    directory.FullName;

                foreach (
                    var part
                    in pathParts)
                {
                    path =
                        Path.Combine(
                            path,
                            part);
                }

                return File.ReadAllText(
                    path);
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be resolved.");
    }
}