using Arty.Api.Services.Artimation;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_bounded_actor_reader_projects_exact_deadlines_and_permissions_in_one_statement(bool direct) =>
        RunActorReaderAsync(async (f, subject, ct) =>
    {
        var now = DateTime.UtcNow; now = new DateTime(now.Ticks - now.Ticks % 10, DateTimeKind.Utc);
        var deadline = now.AddMinutes(10); var grantExpiry = now.AddMinutes(11); var relationExpiry = now.AddMinutes(12);
        await SetBoundedActorDatesAsync(f, direct, deadline, grantExpiry, relationExpiry, ct);
        var gate = new ActorStatementGate(); await using var db = f.OpenActorControl(gate);
        var authority = db.Organizations.Where(value => value.Id == f.ForeignTarget && value.IsActive);
        var pending = ArtimationPersistedActorAuthorityReader.ReadBoundedGuardedAtAsync(db, ActorSelection(subject.Current), now,
            authority.Select(value => value.Id), authority.Where(value => value.UpdatedAtUtc.HasValue).Select(value => value.UpdatedAtUtc!.Value), ct);
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
            Assert.Contains("min(", gate.Sql!, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("role_permissions", gate.Sql); Assert.Contains("permissions", gate.Sql); Assert.Contains("EXISTS", gate.Sql);
            gate.Release(); var result = await pending.WaitAsync(TimeSpan.FromSeconds(15), ct);
            Assert.NotNull(result); Assert.Equal(deadline, result.AuthorityExpiresAtUtc);
            Assert.Equal(DateTimeKind.Utc, result.AuthorityExpiresAtUtc.Kind);
            Assert.True(result.Context.HasPermission(P.Collection.Collect)); Assert.True(result.Context.HasPermission(P.Automation.View));
            if (direct) { Assert.Null(result.GrantExpiresAtUtc); Assert.Null(result.RelationshipExpiresAtUtc); }
            else
            {
                Assert.Equal(grantExpiry, result.GrantExpiresAtUtc); Assert.Equal(relationExpiry, result.RelationshipExpiresAtUtc);
                Assert.Equal(subject.Current.ActorOrganizationId, result.Context.ActorOrganizationId);
                Assert.Equal(subject.Current.AccessGrantId, result.Context.AccessGrantId);
            }
            Assert.Equal(1, gate.StatementCount);
            await using var tenant = f.OpenTenant(); await AssertAtomicCountsAsync(tenant, 0, ct);
        }
        finally { gate.Release(); await pending; }
    }, direct);

    [Theory]
    [InlineData(false, "empty")]
    [InlineData(true, "empty")]
    [InlineData(false, "expired")]
    [InlineData(true, "expired")]
    public Task PostgreSql_bounded_actor_reader_fresh_empty_or_expired_deadline_denies_without_second_query(bool direct, string change) =>
        RunActorReaderAsync(async (f, subject, ct) =>
    {
        var now = DateTime.UtcNow; now = new DateTime(now.Ticks - now.Ticks % 10, DateTimeKind.Utc);
        await SetBoundedActorDatesAsync(f, direct, now.AddMinutes(10), now.AddMinutes(11), now.AddMinutes(12), ct);
        var gate = new ActorStatementGate(); await using var db = f.OpenActorControl(gate);
        var authority = db.Organizations.Where(value => value.Id == f.ForeignTarget && value.IsActive);
        var pending = ArtimationPersistedActorAuthorityReader.ReadBoundedGuardedAtAsync(db, ActorSelection(subject.Current), now,
            authority.Select(value => value.Id), authority.Where(value => value.UpdatedAtUtc.HasValue).Select(value => value.UpdatedAtUtc!.Value), ct);
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
            await using var writer = await f.OpenConnectionAsync(false, ct); await using var command = writer.CreateCommand();
            command.CommandText = change == "empty"
                ? """UPDATE organizations SET "UpdatedAtUtc" = NULL WHERE "Id" = @id"""
                : """UPDATE organizations SET "UpdatedAtUtc" = @deadline WHERE "Id" = @id""";
            command.Parameters.AddWithValue("id", f.ForeignTarget);
            if (change == "expired") command.Parameters.AddWithValue("deadline", now);
            Assert.Equal(1, await command.ExecuteNonQueryAsync(ct));
            gate.Release(); Assert.Null(await pending.WaitAsync(TimeSpan.FromSeconds(15), ct)); Assert.Equal(1, gate.StatementCount);
            await using var ordinary = f.OpenActorControl();
            var valid = await ArtimationPersistedActorAuthorityReader.ReadAtAsync(ordinary, ActorSelection(subject.Current), now, ct);
            Assert.NotNull(valid); ArtimationRunAdmissionAuthority.Require(valid, f.Target, null);
            await using var tenant = f.OpenTenant(); await AssertAtomicCountsAsync(tenant, 0, ct);
        }
        finally { gate.Release(); await pending; }
    }, direct);

    private static async Task SetBoundedActorDatesAsync(Fixture f, bool direct, DateTime deadline,
        DateTime grantExpiry, DateTime relationExpiry, CancellationToken ct)
    {
        await using var connection = await f.OpenConnectionAsync(false, ct); await using var command = connection.CreateCommand();
        command.CommandText = """UPDATE organizations SET "UpdatedAtUtc" = @deadline WHERE "Id" = @id""";
        command.Parameters.AddWithValue("deadline", deadline); command.Parameters.AddWithValue("id", f.ForeignTarget);
        Assert.Equal(1, await command.ExecuteNonQueryAsync(ct));
        if (!direct)
        {
            command.Parameters.Clear(); command.CommandText = """UPDATE third_party_access_grants SET "ExpiresAtUtc" = @expiry WHERE "Id" = @id""";
            command.Parameters.AddWithValue("expiry", grantExpiry); command.Parameters.AddWithValue("id", f.AccessGrantId);
            Assert.Equal(1, await command.ExecuteNonQueryAsync(ct));
            command.Parameters.Clear(); command.CommandText = """UPDATE organization_relationships SET "ExpiresAtUtc" = @expiry WHERE "SourceOrganizationId" = @actor AND "TargetOrganizationId" = @target""";
            command.Parameters.AddWithValue("expiry", relationExpiry); command.Parameters.AddWithValue("actor", f.ActorOrganizationId); command.Parameters.AddWithValue("target", f.Target);
            Assert.Equal(1, await command.ExecuteNonQueryAsync(ct));
        }
    }
}