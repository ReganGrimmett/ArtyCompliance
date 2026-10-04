using System.Data;
using Arty.Api.Data;
using Arty.Api.Data.Identity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Services.Artimation;

public sealed partial class ArtimationStoredActorAuthority
{
    private static async Task LockStringIdAsync<TEntity>(ArtyDbContext db, string id, CancellationToken token) where TEntity : class
    {
        if (!db.Database.IsRelational()) return;
        if (db.Database.CurrentTransaction is null) throw Unavailable();
        var table = QuotedTable<TEntity>(db);
        // Only trusted quoted model table metadata is interpolated. User identifier is a bound string parameter.
        var sql = $"SELECT 1 FROM {table} WHERE \"Id\" = {{0}} FOR SHARE";
        await db.Database.ExecuteSqlRawAsync(sql, new object[] { id }, token);
    }

    private static async Task<IReadOnlyList<PermissionRow>> ReadLockedPermissionsAsync(ArtyDbContext db, Guid roleId, CancellationToken token)
    {
        if (!db.Database.IsRelational())
            return await db.RolePermissions.AsNoTracking().Where(value => value.RoleId == roleId)
                .OrderBy(value => value.Id).Select(value => new PermissionRow(value.Id, value.PermissionId, value.Permission.Name)).ToArrayAsync(token);
        if (db.Database.CurrentTransaction is null) throw Unavailable();
        var mappings = QuotedTable<RolePermission>(db); var permissions = QuotedTable<Permission>(db);
        // Capture the actual locked rows in this one joined query. A later ordinary SELECT could observe a newly
        // inserted permission mapping that this transaction never fenced; those additions wait for the next admission.
        var sql = $"SELECT rp.\"Id\", rp.\"PermissionId\", p.\"Name\" FROM {mappings} rp JOIN {permissions} p ON p.\"Id\" = rp.\"PermissionId\" WHERE rp.\"RoleId\" = @role ORDER BY rp.\"Id\" FOR SHARE OF rp,p";
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = sql; command.CommandTimeout = 30;
        command.Transaction = (System.Data.Common.DbTransaction)db.Database.CurrentTransaction.GetDbTransaction();
        var parameter = command.CreateParameter(); parameter.ParameterName = "role"; parameter.DbType = DbType.Guid; parameter.Value = roleId;
        command.Parameters.Add(parameter);
        var result = new List<PermissionRow>();
        await using var reader = await command.ExecuteReaderAsync(token);
        while (await reader.ReadAsync(token)) result.Add(new(reader.GetGuid(0), reader.GetGuid(1), reader.GetString(2)));
        return result;
    }

    private static async Task<IReadOnlyList<PermissionRow>> ReadPreviousPermissionsAsync(ArtyDbContext db, Guid roleId,
        IReadOnlyList<PermissionRow> previous, CancellationToken token)
    {
        var ids = previous.Select(value => value.MappingId).ToArray();
        var current = await db.RolePermissions.AsNoTracking().Where(value => value.RoleId == roleId && ids.Contains(value.Id))
            .OrderBy(value => value.Id).Select(value => new PermissionRow(value.Id, value.PermissionId, value.Permission.Name)).ToArrayAsync(token);
        // Unchanged exact mapping/Permission identities and names. Added mappings cannot augment the earlier immutable context.
        if (current.Length != previous.Count || current.Where((row, index) => row != previous[index]).Any()) throw Denied();
        return current;
    }

    private static string QuotedTable<TEntity>(ArtyDbContext db) where TEntity : class
    {
        var type = db.Model.FindEntityType(typeof(TEntity)) ?? throw Unavailable();
        static string Quote(string value) => "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        var table = Quote(type.GetTableName() ?? throw Unavailable());
        return type.GetSchema() is { } schema ? Quote(schema) + "." + table : table;
    }
}
