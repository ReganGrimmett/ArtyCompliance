using Arty.Api.Data;
using Arty.Api.Data.Deployment;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Step182;

public sealed class Step182DeploymentPersistenceTests
{
    [Fact]
    public void Storage_binding_is_registered_in_control_plane_model()
    {
        using var db =
            CreateDb();

        Assert.NotNull(
            db.Model.FindEntityType(
                typeof(
                    OrganizationStorageBinding)));
    }

    [Fact]
    public void Storage_binding_key_is_unique_per_organization()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    OrganizationStorageBinding))!;

        Assert.Contains(
            entity.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties
                    .Select(
                        property =>
                            property.Name)
                    .SequenceEqual(
                        new[]
                        {
                            "OrganizationId",
                            "BindingKey"
                        }));
    }

    [Fact]
    public void Database_secret_reference_is_not_concurrency_authority()
    {
        using var db =
            CreateDb();

        var instance =
            db.Model.FindEntityType(
                typeof(
                    Arty.Api.Data.Authority
                        .OrganizationDataInstance))!;

        var property =
            instance.FindProperty(
                "DatabaseCredentialReference");

        Assert.NotNull(property);
        Assert.False(property!.IsConcurrencyToken);
    }

    [Fact]
    public async Task Storage_binding_event_history_is_immutable()
    {
        await using var db =
            CreateDb();

        var value =
            new OrganizationStorageBindingEvent
            {
                OrganizationStorageBindingId =
                    Guid.NewGuid(),

                OrganizationId =
                    Guid.NewGuid(),

                EventType =
                    "Registered",

                BindingKey =
                    "byos",

                State =
                    "Draft",

                ActorUserId =
                    Guid.NewGuid(),

                AccessPath =
                    "DirectMember"
            };

        db.OrganizationStorageBindingEvents.Add(
            value);

        await db.SaveChangesAsync();

        value.EventType =
            "Changed";

        await Assert.ThrowsAsync<
            InvalidOperationException>(
                () =>
                    db.SaveChangesAsync());
    }

    private static ArtyDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    ArtyDbContext>()
                .UseInMemoryDatabase(
                    "step182-persistence-" +
                    Guid.NewGuid())
                .Options;

        return new ArtyDbContext(
            options);
    }
}