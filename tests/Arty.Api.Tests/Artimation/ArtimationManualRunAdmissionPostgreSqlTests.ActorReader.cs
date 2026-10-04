using System.Data.Common;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    private sealed record ActorSubject(ActiveSecurityContext Current, Guid RoleId, Guid MembershipId,
        Guid RelationshipId, Guid CollectMappingId);
    private sealed class ActorStatementGate : DbCommandInterceptor
    {
        private int _reads;
        private readonly TaskCompletionSource<bool> _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Entered => _entered.Task;
        public int StatementCount => Volatile.Read(ref _reads);
        public string? Sql { get; private set; }
        public void Release() => _release.TrySetResult(true);
        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("role_permissions", StringComparison.Ordinal) &&
                command.CommandText.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
            {
                if (Interlocked.Increment(ref _reads) == 1)
                {
                    Sql = command.CommandText; _entered.TrySetResult(true); await _release.Task.WaitAsync(cancellationToken);
                }
            }
            return result;
        }
    }
    private static async Task RunActorReaderAsync(Func<Fixture, ActorSubject, CancellationToken, Task> test, bool direct = false)
    {
        if (!Required) return;
        using var setup = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        await using var fixture = await Fixture.CreateAsync(setup.Token);
        var subject = await fixture.CreateActorSubjectAsync(direct, setup.Token);
        using var body = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        await test(fixture, subject, body.Token);
    }
    [Theory]
    [InlineData("membership")]
    [InlineData("permission")]
    public Task PostgreSql_persisted_actor_reader_affiliation_and_permissions_are_one_final_joined_statement(string revoke) =>
        RunActorReaderAsync(async (f, subject, ct) =>
    {
        var gate = new ActorStatementGate(); await using var db = f.OpenActorControl(gate);
        var selection = ActorSelection(subject.Current);
        var pending = ArtimationPersistedActorAuthorityReader.ReadAtAsync(db, selection, DateTime.UtcNow, ct);
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
            Assert.Contains("third_party_access_grants", gate.Sql); Assert.Contains("organization_memberships", gate.Sql);
            Assert.Contains("EXISTS", gate.Sql); Assert.Contains("role_permissions", gate.Sql);
            Assert.Contains("permissions", gate.Sql); Assert.Contains("organization_relationships", gate.Sql);
            await using var writer = await f.OpenConnectionAsync(false, ct); await using var command = writer.CreateCommand();
            command.CommandText = revoke == "membership"
                ? """DELETE FROM organization_memberships WHERE "Id" = @id"""
                : """DELETE FROM role_permissions WHERE "Id" = @id""";
            command.Parameters.AddWithValue("id", revoke == "membership" ? subject.MembershipId : subject.CollectMappingId);
            Assert.Equal(1, await command.ExecuteNonQueryAsync(ct)); gate.Release();
            var denied = await pending.WaitAsync(TimeSpan.FromSeconds(15), ct);
            if (revoke == "membership") Assert.Null(denied);
            else { Assert.NotNull(denied); Assert.False(denied.HasPermission(P.Collection.Collect)); }
            Assert.Throws<UnauthorizedAccessException>(() => ArtimationRunAdmissionAuthority.Require(denied, f.Target, null));
            Assert.Equal(1, gate.StatementCount);
            await using var restart = f.OpenActorControl();
            var repeated = await ArtimationPersistedActorAuthorityReader.ReadAtAsync(restart, selection, DateTime.UtcNow, ct);
            Assert.Throws<UnauthorizedAccessException>(() => ArtimationRunAdmissionAuthority.Require(repeated, f.Target, null));
            await using var tenant = f.OpenTenant(); await AssertAtomicCountsAsync(tenant, 0, ct);
        }
        finally { gate.Release(); await pending; }
    });
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_persisted_actor_reader_guard_is_composed_into_the_same_final_statement_for_each_access_path(bool direct) =>
        RunActorReaderAsync(async (f, subject, ct) =>
    {
        var gate = new ActorStatementGate(); await using var db = f.OpenActorControl(gate);
        var selection = ActorSelection(subject.Current);
        // The guard's identity is separate from Actor and Target. This isolates guard composition from normal Actor liveness.
        var authorityIds = db.Organizations.Where(value => value.Id == f.ForeignTarget && value.IsActive).Select(value => value.Id);
        var pending = ArtimationPersistedActorAuthorityReader.ReadGuardedAtAsync(db, selection, DateTime.UtcNow, authorityIds, ct);
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
            Assert.Contains("EXISTS", gate.Sql); Assert.Contains("role_permissions", gate.Sql);
            await using var writer = await f.OpenConnectionAsync(false, ct); await using var command = writer.CreateCommand();
            command.CommandText = """UPDATE organizations SET "IsActive" = FALSE WHERE "Id" = @id""";
            command.Parameters.AddWithValue("id", f.ForeignTarget); Assert.Equal(1, await command.ExecuteNonQueryAsync(ct));
            gate.Release(); Assert.Null(await pending.WaitAsync(TimeSpan.FromSeconds(15), ct)); Assert.Equal(1, gate.StatementCount);
            await using var ordinary = f.OpenActorControl();
            var stillValid = await ArtimationPersistedActorAuthorityReader.ReadAtAsync(ordinary, selection, DateTime.UtcNow, ct);
            Assert.NotNull(stillValid); ArtimationRunAdmissionAuthority.Require(stillValid, f.Target, null);
            await using var tenant = f.OpenTenant(); await AssertAtomicCountsAsync(tenant, 0, ct);
        }
        finally { gate.Release(); await pending; }
    }, direct);
    private static ArtimationPersistedActorSelection ActorSelection(ActiveSecurityContext current) =>
        new(current.UserId, current.ActorOrganizationId!.Value, current.TargetOrganizationId, current.AssessmentId,
            current.AccessPath.ToString(), current.Designation?.ToString(), current.AccessGrantId);

    private sealed partial class Fixture
    {
        public ArtyDbContext OpenActorControl(IInterceptor? interceptor = null)
        {
            var options = new DbContextOptionsBuilder<ArtyDbContext>(_central.Options<ArtyDbContext>());
            if (interceptor is not null) options.AddInterceptors(interceptor);
            return new(options.Options);
        }
        public async Task<ActorSubject> CreateActorSubjectAsync(bool direct, CancellationToken ct)
        {
            await using var db = OpenActorControl();
            var types = new[] { typeof(User), typeof(ArtyRole), typeof(Permission), typeof(OrganizationMembership),
                typeof(OrganizationRelationship), typeof(ThirdPartyAccessGrant), typeof(RolePermission) };
            var existing = types.Append(typeof(Organization)).ToArray();
            foreach (var type in types)
            {
                var entity = db.Model.FindEntityType(type)!; var store = StoreObjectIdentifier.Table(entity.GetTableName()!, entity.GetSchema());
                var columns = entity.GetProperties().Select(property =>
                    Quote(property.GetColumnName(store)!) + " " + (property.GetColumnType() ?? property.GetRelationalTypeMapping().StoreType) +
                    (property.IsNullable ? string.Empty : " NOT NULL")).ToList();
                columns.Add("PRIMARY KEY (" + string.Join(",", entity.FindPrimaryKey()!.Properties.Select(property => Quote(property.GetColumnName(store)!))) + ")");
                foreach (var index in entity.GetIndexes().Where(value => value.IsUnique))
                    columns.Add("UNIQUE (" + string.Join(",", index.Properties.Select(property => Quote(property.GetColumnName(store)!))) + ")");
                foreach (var foreign in entity.GetForeignKeys().Where(value => existing.Contains(value.PrincipalEntityType.ClrType)))
                {
                    var principal = StoreObjectIdentifier.Table(foreign.PrincipalEntityType.GetTableName()!, foreign.PrincipalEntityType.GetSchema());
                    columns.Add("FOREIGN KEY (" + string.Join(",", foreign.Properties.Select(property => Quote(property.GetColumnName(store)!))) +
                        ") REFERENCES " + Quote(principal.Name) + " (" + string.Join(",", foreign.PrincipalKey.Properties.Select(property => Quote(property.GetColumnName(principal)!))) +
                        ") ON DELETE " + (foreign.DeleteBehavior == DeleteBehavior.Cascade ? "CASCADE" : "RESTRICT"));
                }
                var sql = "CREATE TABLE " + Quote(store.Name) + " (" + string.Join(",", columns) + ")";
                await db.Database.ExecuteSqlRawAsync(sql, ct);
            }
            if (!direct) db.Organizations.Add(new Organization { Id = ActorOrganizationId, Name = "Current Provider Actor", Slug = "current-actor" });
            var current = direct ? Current with { ActorOrganizationId = Target, AccessPath = AccessPath.DirectMember, Designation = null, AccessGrantId = null } : Current;
            var user = new User { Id = UserId.ToString("D"), DisplayName = "Persisted PostgreSQL Actor", IsActive = true };
            var role = new ArtyRole { Name = "actual-actor-role" }; var employee = new ArtyRole { Name = "provider-membership-role" };
            var member = new OrganizationMembership { UserId = user.Id, OrganizationId = current.ActorOrganizationId!.Value,
                RoleId = direct ? role.Id : employee.Id };
            var relationship = new OrganizationRelationship { SourceOrganizationId = ActorOrganizationId, TargetOrganizationId = Target,
                RelationshipType = OrganizationRelationshipType.ProviderClient, EffectiveFromUtc = DateTime.UtcNow.AddDays(-1), ExpiresAtUtc = DateTime.UtcNow.AddDays(1) };
            db.AddRange(user, role, employee, member);
            if (!direct)
            {
                db.OrganizationRelationships.Add(relationship);
                db.ThirdPartyAccessGrants.Add(new ThirdPartyAccessGrant { Id = AccessGrantId, UserId = user.Id,
                    TargetOrganizationId = Target, ActorOrganizationId = ActorOrganizationId, OrganizationRelationshipId = relationship.Id,
                    AccessPath = AccessPath.ProviderDelegated, Designation = AccessDesignation.Consultant, RoleId = role.Id,
                    EffectiveFromUtc = DateTime.UtcNow.AddDays(-1), ExpiresAtUtc = DateTime.UtcNow.AddDays(1) });
            }
            Guid collect = Guid.Empty;
            foreach (var name in current.Permissions.Concat(new[] { P.Schedule.Manage, P.Schedule.Pause, P.Schedule.Resume }))
            {
                var permission = new Permission { Name = name, Module = "Artimation", Description = "Current persisted role" };
                var mapping = new RolePermission { RoleId = role.Id, PermissionId = permission.Id };
                db.AddRange(permission, mapping);
                if (name == P.Collection.Collect) collect = mapping.Id;
            }
            await db.SaveChangesAsync(ct); Assert.NotEqual(Guid.Empty, collect);
            return new(current, role.Id, member.Id, relationship.Id, collect);
        }
    }
}
