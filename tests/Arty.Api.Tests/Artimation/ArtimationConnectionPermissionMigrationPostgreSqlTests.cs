using Arty.Api.Migrations;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationConnectionPermissionMigrationPostgreSqlTests
{
    private static bool Required => Environment.GetEnvironmentVariable("ARTY_REQUIRE_POSTGRES_REGRESSION") == "1";
    private static readonly Guid AdministratorRoleId = Guid.Parse("09dc45a6-4aef-4f4a-a842-12b85ea95001");
    private static readonly Guid ViewerRoleId = Guid.Parse("09dc45a6-4aef-4f4a-a842-12b85ea95002");
    private static readonly IReadOnlyDictionary<string, Guid> CanonicalPermissions = new Dictionary<string, Guid>
    {
        [ArtyPermissions.Artimation.Connection.View] = Guid.Parse("5c5d8991-086f-46e5-a5de-f354618c6f01"),
        [ArtyPermissions.Artimation.Connection.Create] = Guid.Parse("5c5d8991-086f-46e5-a5de-f354618c6f02"),
        [ArtyPermissions.Artimation.Connection.Validate] = Guid.Parse("5c5d8991-086f-46e5-a5de-f354618c6f03"),
        [ArtyPermissions.Artimation.Connection.Publish] = Guid.Parse("5c5d8991-086f-46e5-a5de-f354618c6f04"),
        [ArtyPermissions.Artimation.Connection.Activate] = Guid.Parse("5c5d8991-086f-46e5-a5de-f354618c6f05"),
        [ArtyPermissions.Artimation.Connection.Disable] = Guid.Parse("5c5d8991-086f-46e5-a5de-f354618c6f06"),
        [ArtyPermissions.Artimation.Connection.Retire] = Guid.Parse("5c5d8991-086f-46e5-a5de-f354618c6f07")
    };

    [Fact]
    public async Task PostgreSql_permission_migration_registers_idempotently_without_backfill_and_preserves_explicit_grants_on_down()
    {
        if (!Required) return;
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        await using var database = await Database.CreateAsync(deadline.Token);
        await using var connection = await database.OpenAsync(deadline.Token);
        // This fixture verifies the migration's actual SQL against the prior central permission schema.
        // It does not claim acceptance of the complete central migration chain or tenant schema.
        await ExecuteAsync(connection, """
            CREATE TABLE permissions (
                "Id" uuid PRIMARY KEY,
                "Name" character varying(150) NOT NULL UNIQUE,
                "Module" character varying(100) NOT NULL,
                "Description" character varying(500));
            CREATE TABLE roles (
                "Id" uuid PRIMARY KEY,
                "Name" character varying(150) NOT NULL);
            CREATE TABLE role_permissions (
                "Id" uuid PRIMARY KEY,
                "RoleId" uuid NOT NULL REFERENCES roles("Id") ON DELETE CASCADE,
                "PermissionId" uuid NOT NULL REFERENCES permissions("Id") ON DELETE CASCADE,
                UNIQUE ("RoleId", "PermissionId"));
            INSERT INTO permissions ("Id", "Name", "Module", "Description") VALUES
                ('52bc81e6-51bb-469b-9319-ff22d1871001', 'artimation.view', 'Artimation', 'Existing legacy view.'),
                ('52bc81e6-51bb-469b-9319-ff22d1871002', 'artimation.manage', 'Artimation', 'Existing legacy management.');
            INSERT INTO roles ("Id", "Name") VALUES
                ('09dc45a6-4aef-4f4a-a842-12b85ea95001', 'Existing Administrator'),
                ('09dc45a6-4aef-4f4a-a842-12b85ea95002', 'Existing Viewer');
            INSERT INTO role_permissions ("Id", "RoleId", "PermissionId") VALUES
                ('548aa6f7-068f-4e9c-9618-0f9fc68f1001', '09dc45a6-4aef-4f4a-a842-12b85ea95001', '52bc81e6-51bb-469b-9319-ff22d1871002'),
                ('548aa6f7-068f-4e9c-9618-0f9fc68f1002', '09dc45a6-4aef-4f4a-a842-12b85ea95002', '52bc81e6-51bb-469b-9319-ff22d1871001');
            """, deadline.Token);
        var priorPermissions = await ReadPermissionsAsync(connection, deadline.Token);
        var priorGrants = await ReadGrantsAsync(connection, deadline.Token);
        var priorRoles = await ReadRolesAsync(connection, deadline.Token);
        Assert.Equal(2, priorPermissions.Length);
        Assert.Equal(2, priorGrants.Length);
        Assert.Equal(new[] { AdministratorRoleId, ViewerRoleId }, priorRoles.Select(value => value.Id));

        var migration = new Step241GConnectionPermissions();
        var registration = Assert.IsType<SqlOperation>(Assert.Single(migration.UpOperations));
        Assert.False(registration.SuppressTransaction);
        await ExecuteMigrationAsync(connection, migration.UpOperations, deadline.Token);
        var registered = await ReadPermissionsAsync(connection, deadline.Token);
        var canonical = registered.Where(value => value.Name.StartsWith("artimation.connection.", StringComparison.Ordinal)).ToArray();
        Assert.Equal(7, canonical.Length);
        Assert.Equal(9, registered.Length);
        foreach (var expected in CanonicalPermissions)
        {
            var actual = Assert.Single(canonical, value => value.Name == expected.Key);
            Assert.Equal(expected.Value, actual.Id);
            Assert.Equal("Artimation", actual.Module);
            Assert.False(string.IsNullOrWhiteSpace(actual.Description));
        }
        Assert.Equal(priorPermissions, registered.Where(value => !CanonicalPermissions.ContainsKey(value.Name)).ToArray());
        Assert.Equal(priorRoles, await ReadRolesAsync(connection, deadline.Token));
        Assert.Equal(priorGrants, await ReadGrantsAsync(connection, deadline.Token));
        // A legacy administrator must not acquire a new Connection capability through registration.
        Assert.DoesNotContain(await ReadGrantsAsync(connection, deadline.Token),
            value => CanonicalPermissions.Values.Contains(value.PermissionId));

        await ExecuteMigrationAsync(connection, migration.UpOperations, deadline.Token);
        Assert.Equal(registered, await ReadPermissionsAsync(connection, deadline.Token));
        Assert.Equal(priorGrants, await ReadGrantsAsync(connection, deadline.Token));
        Assert.Equal(priorRoles, await ReadRolesAsync(connection, deadline.Token));

        // Simulate a subsequent explicit administrator assignment in this synthetic database.
        // Rollback must preserve both the canonical registration and this intentionally assigned grant.
        await using (var grant = connection.CreateCommand())
        {
            grant.CommandTimeout = 15;
            grant.CommandText = """
                INSERT INTO role_permissions ("Id", "RoleId", "PermissionId")
                VALUES (@grantId, @roleId, @permissionId)
                """;
            grant.Parameters.AddWithValue("grantId", Guid.NewGuid());
            grant.Parameters.AddWithValue("roleId", AdministratorRoleId);
            grant.Parameters.AddWithValue("permissionId", CanonicalPermissions[ArtyPermissions.Artimation.Connection.Publish]);
            await grant.ExecuteNonQueryAsync(deadline.Token);
        }
        var assignedGrants = await ReadGrantsAsync(connection, deadline.Token);
        Assert.Equal(3, assignedGrants.Length);
        Assert.Single(assignedGrants, value => CanonicalPermissions.Values.Contains(value.PermissionId));
        Assert.Empty(migration.DownOperations);
        await ExecuteMigrationAsync(connection, migration.DownOperations, deadline.Token);
        Assert.Equal(registered, await ReadPermissionsAsync(connection, deadline.Token));
        Assert.Equal(assignedGrants, await ReadGrantsAsync(connection, deadline.Token));
        Assert.Equal(priorRoles, await ReadRolesAsync(connection, deadline.Token));

        await ExecuteMigrationAsync(connection, migration.UpOperations, deadline.Token);
        await using var restart = await database.OpenAsync(deadline.Token);
        Assert.Equal(registered, await ReadPermissionsAsync(restart, deadline.Token));
        Assert.Equal(assignedGrants, await ReadGrantsAsync(restart, deadline.Token));
        Assert.Equal(priorRoles, await ReadRolesAsync(restart, deadline.Token));
    }

    private static async Task ExecuteMigrationAsync(NpgsqlConnection connection,
        IReadOnlyList<MigrationOperation> operations, CancellationToken cancellationToken)
    {
        foreach (var operation in operations)
            await ExecuteAsync(connection, Assert.IsType<SqlOperation>(operation).Sql, cancellationToken);
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = 15;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<PermissionRow[]> ReadPermissionsAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """SELECT "Id", "Name", "Module", "Description" FROM permissions ORDER BY "Name" """;
        command.CommandTimeout = 15;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<PermissionRow>();
        while (await reader.ReadAsync(cancellationToken))
            rows.Add(new(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.IsDBNull(3) ? null : reader.GetString(3)));
        return rows.ToArray();
    }

    private static async Task<RoleRow[]> ReadRolesAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """SELECT "Id", "Name" FROM roles ORDER BY "Id" """;
        command.CommandTimeout = 15;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<RoleRow>();
        while (await reader.ReadAsync(cancellationToken)) rows.Add(new(reader.GetGuid(0), reader.GetString(1)));
        return rows.ToArray();
    }

    private static async Task<GrantRow[]> ReadGrantsAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """SELECT "Id", "RoleId", "PermissionId" FROM role_permissions ORDER BY "Id" """;
        command.CommandTimeout = 15;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<GrantRow>();
        while (await reader.ReadAsync(cancellationToken)) rows.Add(new(reader.GetGuid(0), reader.GetGuid(1), reader.GetGuid(2)));
        return rows.ToArray();
    }

    private sealed record PermissionRow(Guid Id, string Name, string Module, string? Description);
    private sealed record RoleRow(Guid Id, string Name);
    private sealed record GrantRow(Guid Id, Guid RoleId, Guid PermissionId);

    private sealed class Database(string adminConnectionString, string databaseName, string testConnectionString) : IAsyncDisposable
    {
        public static async Task<Database> CreateAsync(CancellationToken cancellationToken)
        {
            var source = Environment.GetEnvironmentVariable("ARTY_STEP240EB2C3_POSTGRES");
            Assert.False(string.IsNullOrWhiteSpace(source), "Configured local PostgreSQL acceptance connection is required.");
            var name = "arty_step241g_permissions_" + Guid.NewGuid().ToString("N");
            var admin = new NpgsqlConnectionStringBuilder(source) { Database = "postgres", Pooling = false }.ConnectionString;
            var test = new NpgsqlConnectionStringBuilder(source) { Database = name, Pooling = false }.ConnectionString;
            var database = new Database(admin, name, test);
            try
            {
                await using var connection = new NpgsqlConnection(admin);
                await connection.OpenAsync(cancellationToken);
                await ExecuteAsync(connection, $"""CREATE DATABASE "{name}" """, cancellationToken);
                return database;
            }
            catch
            {
                await database.DisposeAsync();
                throw;
            }
        }

        public async Task<NpgsqlConnection> OpenAsync(CancellationToken cancellationToken)
        {
            var connection = new NpgsqlConnection(testConnectionString);
            try
            {
                await connection.OpenAsync(cancellationToken);
                return connection;
            }
            catch
            {
                await connection.DisposeAsync();
                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            // Cleanup uses an independent deadline, including after a failed/cancelled assertion.
            using var cleanupDeadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            await using var connection = new NpgsqlConnection(adminConnectionString);
            await connection.OpenAsync(cleanupDeadline.Token);
            await ExecuteAsync(connection, $"""DROP DATABASE IF EXISTS "{databaseName}" WITH (FORCE)""", cleanupDeadline.Token);
        }
    }
}