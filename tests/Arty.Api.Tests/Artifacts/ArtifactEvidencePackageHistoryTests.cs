using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artifacts;

public sealed class ArtifactEvidencePackageHistoryTests
{
    [Theory]
    [InlineData("snapshot")]
    [InlineData("delete")]
    [InlineData("detached-parent")]
    [InlineData("append")]
    [InlineData("package-thaw")]
    [InlineData("package-delete")]
    public async Task Finalized_history_rejects_mutation_even_with_forged_tracked_originals(string change)
    {
        var options=new DbContextOptionsBuilder<TenantDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db=new TenantDbContext(options);
        var frozen=Package();var draft=Package();var binding=new ArtifactEvidencePackageBinding{ArtifactEvidencePackageId=frozen.Id,
            AssessmentId=frozen.AssessmentId,ArtifactId=Guid.NewGuid(),ArtifactVersionId=Guid.NewGuid(),ArtifactOwnerOrganizationId=frozen.TargetOrganizationId,
            FileNameSnapshot="original.csv",Sha256HashSnapshot=new string('a',64)};
        db.AddRange(frozen,draft,binding);await db.SaveChangesAsync();
        frozen.State=ArtifactEvidencePackageStates.Finalized;frozen.FinalizedAtUtc=DateTime.UtcNow;frozen.FinalizedByUserId=frozen.CreatedByUserId;
        await db.SaveChangesAsync();db.ChangeTracker.Clear();
        switch(change)
        {
            case "snapshot": (await db.ArtifactEvidencePackageBindings.SingleAsync()).ArtifactVersionId=Guid.NewGuid();break;
            case "delete": db.Remove(await db.ArtifactEvidencePackageBindings.SingleAsync());break;
            case "detached-parent":
                var forged=new ArtifactEvidencePackageBinding{Id=binding.Id,ArtifactEvidencePackageId=draft.Id};db.Attach(forged);
                db.Entry(forged).Property(x=>x.ArtifactEvidencePackageId).IsModified=true;break;
            case "append": db.ArtifactEvidencePackageBindings.Add(new(){ArtifactEvidencePackageId=frozen.Id,ArtifactId=Guid.NewGuid(),ArtifactVersionId=Guid.NewGuid()});break;
            case "package-thaw":
                var thaw=new ArtifactEvidencePackage{Id=frozen.Id,State=ArtifactEvidencePackageStates.Draft};db.Attach(thaw);
                db.Entry(thaw).Property(x=>x.State).IsModified=true;break;
            case "package-delete": db.Remove(await db.ArtifactEvidencePackages.SingleAsync(x=>x.Id==frozen.Id));break;
        }
        await Assert.ThrowsAsync<InvalidOperationException>(()=>db.SaveChangesAsync());
        await using var verification=new TenantDbContext(options);
        Assert.Equal(frozen.Id,(await verification.ArtifactEvidencePackageBindings.SingleAsync()).ArtifactEvidencePackageId);
        Assert.Equal(binding.ArtifactVersionId,(await verification.ArtifactEvidencePackageBindings.SingleAsync()).ArtifactVersionId);
        Assert.Equal(ArtifactEvidencePackageStates.Finalized,(await verification.ArtifactEvidencePackages.SingleAsync(x=>x.Id==frozen.Id)).State);
    }
    [Fact]
    public void Synchronous_save_enforces_the_same_finalized_history_boundary()
    {
        using var db=new TenantDbContext(new DbContextOptionsBuilder<TenantDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var package=Package();db.Add(package);db.SaveChanges();package.State=ArtifactEvidencePackageStates.Finalized;db.SaveChanges();
        package.Name="rewritten";Assert.Throws<InvalidOperationException>(()=>db.SaveChanges());
    }
    [Fact]
    public async Task Draft_snapshots_remain_editable()
    {
        await using var db=new TenantDbContext(new DbContextOptionsBuilder<TenantDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var package=Package();var binding=new ArtifactEvidencePackageBinding{ArtifactEvidencePackageId=package.Id,ArtifactId=Guid.NewGuid(),ArtifactVersionId=Guid.NewGuid()};
        db.AddRange(package,binding);await db.SaveChangesAsync();binding.FileNameSnapshot="draft.csv";await db.SaveChangesAsync();
        Assert.Equal("draft.csv",(await db.ArtifactEvidencePackageBindings.AsNoTracking().SingleAsync()).FileNameSnapshot);
    }
    private static ArtifactEvidencePackage Package()=>new(){AssessmentId=Guid.NewGuid(),TargetOrganizationId=Guid.NewGuid(),
        CreatedByUserId=Guid.NewGuid(),Name="Historical preparation",VersionNumber=1};
}
