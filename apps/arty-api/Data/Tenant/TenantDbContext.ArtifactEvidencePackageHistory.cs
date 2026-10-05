using Microsoft.EntityFrameworkCore.Metadata;
using System.Data;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    private bool RequiresArtifactEvidencePackageFence()
    {
        if(Database.ProviderName!="Npgsql.EntityFrameworkCore.PostgreSQL") return false;
        ChangeTracker.DetectChanges();
        return ChangeTracker.Entries<ArtifactEvidencePackage>().Any(x=>x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted) ||
            ChangeTracker.Entries<ArtifactEvidencePackageBinding>().Any(x=>x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted);
    }

    private async Task LockArtifactEvidencePackagesAsync(CancellationToken ct)
    {
        var changed=ChangeTracker.Entries<ArtifactEvidencePackageBinding>().Where(x=>x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToArray();
        var bindingIds=changed.Select(x=>x.Entity.Id).Distinct().Order().ToArray();
        await LockPackageRowsAsync<ArtifactEvidencePackageBinding>(bindingIds,ct);
        var persisted=bindingIds.Length==0 ? Array.Empty<Guid>() : await ArtifactEvidencePackageBindings.AsNoTracking()
            .Where(x=>bindingIds.Contains(x.Id)).Select(x=>x.ArtifactEvidencePackageId).ToArrayAsync(ct);
        var packages=ChangeTracker.Entries<ArtifactEvidencePackage>().Where(x=>x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).Select(x=>x.Entity.Id);
        var parents=packages.Concat(persisted).Concat(changed.Select(x=>x.Entity.ArtifactEvidencePackageId))
            .Concat(changed.Where(x=>x.State!=EntityState.Added).Select(x=>x.OriginalValues.GetValue<Guid>(nameof(ArtifactEvidencePackageBinding.ArtifactEvidencePackageId))))
            .Distinct().Order().ToArray();
        await LockPackageRowsAsync<ArtifactEvidencePackage>(parents,ct);
    }
    private async Task LockPackageRowsAsync<T>(Guid[] ids,CancellationToken ct) where T:class
    {
        foreach(var id in ids) await Database.ExecuteSqlRawAsync(PackageHistoryLockSql<T>(),[id],ct);
    }
    private async Task<int> SaveArtifactEvidencePackagesAsync(bool accept,CancellationToken ct)
    {
        if(System.Transactions.Transaction.Current is not null) throw new InvalidOperationException("Package history requires an explicit owned database transaction.");
        await using var owned=Database.CurrentTransaction is null ? await Database.BeginTransactionAsync(IsolationLevel.ReadCommitted,ct) : null;
        await LockArtifactEvidencePackagesAsync(ct);EnforceDefinitionHistoryInvariants();
        var saved=await base.SaveChangesAsync(accept,ct);if(owned is not null) await owned.CommitAsync(ct);return saved;
    }
    private void LockArtifactEvidencePackages()
    {
        var changed=ChangeTracker.Entries<ArtifactEvidencePackageBinding>().Where(x=>x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToArray();
        var ids=changed.Select(x=>x.Entity.Id).Distinct().Order().ToArray();
        foreach(var id in ids) Database.ExecuteSqlRaw(PackageHistoryLockSql<ArtifactEvidencePackageBinding>(),id);
        var persisted=ids.Length==0 ? Array.Empty<Guid>() : ArtifactEvidencePackageBindings.AsNoTracking().Where(x=>ids.Contains(x.Id)).Select(x=>x.ArtifactEvidencePackageId).ToArray();
        var parents=ChangeTracker.Entries<ArtifactEvidencePackage>().Where(x=>x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).Select(x=>x.Entity.Id)
            .Concat(persisted).Concat(changed.Select(x=>x.Entity.ArtifactEvidencePackageId))
            .Concat(changed.Where(x=>x.State!=EntityState.Added).Select(x=>x.OriginalValues.GetValue<Guid>(nameof(ArtifactEvidencePackageBinding.ArtifactEvidencePackageId))))
            .Distinct().Order().ToArray();
        foreach(var id in parents) Database.ExecuteSqlRaw(PackageHistoryLockSql<ArtifactEvidencePackage>(),id);
    }
    private string PackageHistoryLockSql<T>() where T:class
    {
        var entity=Model.FindEntityType(typeof(T)) ?? throw new InvalidOperationException("Package history model is unavailable.");
        static string Quote(string name)=>"\""+name.Replace("\"","\"\"")+"\"";
        var table=Quote(entity.GetTableName()!);if(entity.GetSchema() is {} schema) table=Quote(schema)+"."+table;
        var store=StoreObjectIdentifier.Table(entity.GetTableName()!,entity.GetSchema());var column=Quote(entity.FindPrimaryKey()!.Properties.Single().GetColumnName(store)!);
        return "SELECT "+column+" FROM "+table+" WHERE "+column+" = {0} FOR UPDATE";
    }

    private int SaveArtifactEvidencePackages(bool accept)
    {
        if(System.Transactions.Transaction.Current is not null) throw new InvalidOperationException("Package history requires an explicit owned database transaction.");
        using var owned=Database.CurrentTransaction is null ? Database.BeginTransaction(IsolationLevel.ReadCommitted) : null;
        LockArtifactEvidencePackages();EnforceDefinitionHistoryInvariants();
        var saved=base.SaveChanges(accept);owned?.Commit();return saved;
    }

    private void EnforceArtifactEvidencePackageHistory()
    {
        var packages=ChangeTracker.Entries<ArtifactEvidencePackage>().Where(x=>x.State is EntityState.Modified or EntityState.Deleted).ToArray();
        var bindings=ChangeTracker.Entries<ArtifactEvidencePackageBinding>().Where(x=>x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToArray();
        if(packages.Length==0 && bindings.Length==0) return;
        var modifiedBindingIds=bindings.Where(x=>x.State!=EntityState.Added).Select(x=>x.Entity.Id).ToArray();
        var persistedParents=modifiedBindingIds.Length==0 ? Array.Empty<Guid>() : ArtifactEvidencePackageBindings.AsNoTracking()
            .Where(x=>modifiedBindingIds.Contains(x.Id)).Select(x=>x.ArtifactEvidencePackageId).ToArray();
        var ids=packages.Select(x=>x.Entity.Id).Concat(persistedParents).Concat(bindings.Select(x=>x.Entity.ArtifactEvidencePackageId))
            .Concat(bindings.Where(x=>x.State!=EntityState.Added).Select(x=>x.OriginalValues.GetValue<Guid>(nameof(ArtifactEvidencePackageBinding.ArtifactEvidencePackageId)))).Distinct().ToArray();
        // Read persisted state as well as tracked originals: attaching a forged Draft
        // original must not permit rewriting a previously finalized package.
        var frozen=ArtifactEvidencePackages.AsNoTracking().Where(x=>ids.Contains(x.Id)&&x.State==ArtifactEvidencePackageStates.Finalized)
            .Select(x=>x.Id).ToHashSet();
        if(persistedParents.Any(frozen.Contains) || packages.Any(x=>frozen.Contains(x.Entity.Id)) || bindings.Any(x=>frozen.Contains(x.Entity.ArtifactEvidencePackageId) ||
            (x.State!=EntityState.Added&&frozen.Contains(x.OriginalValues.GetValue<Guid>(nameof(ArtifactEvidencePackageBinding.ArtifactEvidencePackageId))))))
            throw new InvalidOperationException("Finalized evidence packages and exact-version snapshots are immutable.");
    }
}
