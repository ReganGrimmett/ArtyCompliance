using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class
    ArtimationScriptTestRunPersistenceContractTests
{
    [Fact]
    public void Test_run_entity_is_in_tenant_model()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString())
                .Options;

        using var db =
            new TenantDbContext(
                options);

        var entity =
            db.Model.FindEntityType(
                typeof(
                    ArtimationScriptTestRun));

        Assert.NotNull(
            entity);
    }

    [Fact]
    public void Test_run_persistence_has_no_script_plaintext_or_secret_property()
    {
        var names =
            typeof(ArtimationScriptTestRun)
                .GetProperties()
                .Select(
                    value =>
                        value.Name)
                .ToHashSet(
                    StringComparer.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "ScriptContent",
            names);

        Assert.DoesNotContain(
            "ScriptContentBase64",
            names);

        Assert.DoesNotContain(
            "CredentialReference",
            names);

        Assert.DoesNotContain(
            "Secret",
            names);

        Assert.DoesNotContain(
            "Password",
            names);
    }

    [Fact]
    public void Draft_test_contract_is_distinct_from_published_execution()
    {
        var names =
            typeof(
                Arty.Application.Artimation.Windows
                    .WindowsPowerShellTestExecutionRequest)
                .GetProperties()
                .Select(
                    value =>
                        value.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        Assert.Contains(
            "ValidationSnapshotId",
            names);

        Assert.Contains(
            "DraftFingerprint",
            names);

        Assert.DoesNotContain(
            "ScriptVersionId",
            names);

        Assert.DoesNotContain(
            "ScriptPublicationFingerprint",
            names);
    }
}