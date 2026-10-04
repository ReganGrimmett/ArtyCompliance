using System.Text.Json;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunBatchTests
{
    [Fact]
    public async Task Bulk_manifest_is_immutable_identifier_only_and_idempotent_without_admitting_at_creation()
    {
        await using var f=await ArtimationRunBatchFixture.CreateAsync();var first=await f.CreateBatchAsync();var replay=await f.CreateBatchAsync();
        Assert.Equal(JsonSerializer.Serialize(first),JsonSerializer.Serialize(replay));await f.AssertRunsAsync(0);
        await using var central=f.Creator.Source.OpenControl();var batch=await central.ArtimationRunBatches.SingleAsync();var item=await central.ArtimationRunBatchItems.SingleAsync();
        ArtimationRunBatchRules.RequireSeal(batch,new[]{item});Assert.Equal(f.Creator.Current.AccessGrantId,item.AccessGrantId);Assert.Equal(f.Owner,item.OwnerOrganizationId);
        Assert.DoesNotContain("secretref",JsonSerializer.Serialize(batch)+JsonSerializer.Serialize(item),StringComparison.OrdinalIgnoreCase);
        Assert.Null(item.JobId);Assert.Equal("Pending",item.Outcome);
        batch.Key="altered";await Assert.ThrowsAsync<InvalidOperationException>(()=>central.SaveChangesAsync());
    }
    [Theory]
    [InlineData("order")][InlineData("version")][InlineData("user")]
    public async Task Same_owner_key_does_not_alias_a_different_immutable_selection_or_original_user(string change)
    {
        await using var f=await ArtimationRunBatchFixture.CreateAsync();await f.AddForeignGrantAsync();
        var other=f.Selection with{TargetOrganizationId=f.Creator.Source.ForeignTarget};await f.CreateBatchAsync("immutable-key",other);
        var current=change=="user"?f.Current with{UserId=Guid.NewGuid()}:f.Current;
        var items=change=="order"?new[]{other,f.Selection}:new[]{f.Selection with{ArtifactDefinitionVersionId=Guid.NewGuid()},other};
        await Assert.ThrowsAnyAsync<Exception>(()=>f.Service.CreateAsync(f.Owner,new("immutable-key",items),current));await f.AssertRunsAsync(0);
    }
    [Theory]
    [InlineData("delegated")][InlineData("external")][InlineData("target")][InlineData("collect")][InlineData("bulk")][InlineData("view")]
    public async Task Owner_manifest_never_accepts_delegated_frontend_or_incomplete_bulk_authority(string change)
    {
        await using var f=await ArtimationRunBatchFixture.CreateAsync();var current=change switch{
            "delegated"=>f.Creator.Current,"external"=>f.Current with{AccessPath=AccessPath.ExternalGrant},"target"=>f.Current with{TargetOrganizationId=f.Target},
            _=>f.Current with{Permissions=f.Current.Permissions.Where(x=>x!=(change=="bulk"?ArtyPermissions.Artimation.Collection.BulkCollect:
                change=="collect"?ArtyPermissions.Artimation.Collection.Collect:ArtyPermissions.Artimation.Automation.View)).ToHashSet()}};
        await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>f.Service.CreateAsync(f.Owner,new("owner-denied",new[]{f.Selection}),current));await f.AssertRunsAsync(0);
    }
    [Theory]
    [InlineData("membership")][InlineData("user")][InlineData("actor")][InlineData("role-remap")]
    public async Task Current_saved_owner_authority_is_reloaded_even_when_request_context_still_has_permissions(string change)
    {
        await using var f=await ArtimationRunBatchFixture.CreateAsync();await f.Creator.MutateAsync(change);
        await Assert.ThrowsAnyAsync<Exception>(()=>f.CreateBatchAsync());await f.AssertRunsAsync(0);
    }
    [Fact]
    public async Task Durable_sweep_admits_one_atomic_bulk_origin_and_restart_does_not_create_a_second_run()
    {
        await using var f=await ArtimationRunBatchFixture.CreateAsync();var state=await f.CreateBatchAsync();
        Assert.Equal(1,await f.Service.SweepAsync(f.Options,default));var after=await f.Service.GetAsync(f.Owner,state.Id,f.Current);
        Assert.Equal("Queued",Assert.Single(after.Items).Outcome);await f.AssertRunsAsync(1);
        Assert.Equal(0,await f.Service.SweepAsync(f.Options,default));await f.AssertRunsAsync(1);
        var selected=await f.ReadAsync(state.Id);await using var target=f.Creator.Source.Open();
        var run=await f.Admission.AdmitBulkAsync(target,selected.Batch,selected.Item,f.Creator.Authority,default);Assert.True(run.WasReplay);
        var receipt=await target.ArtimationRunAdmissions.SingleAsync();var intent=await target.ArtimationRunBatchIntents.SingleAsync();
        Assert.Equal("Bulk",receipt.OperationKind);Assert.Equal(state.Id,receipt.BatchId);Assert.Equal(run.Job.Id,intent.JobId);
        Assert.Equal(f.Owner,receipt.ActorOrganizationId);Assert.Equal(f.Target,receipt.TargetOrganizationId);Assert.NotEqual(f.Owner,f.Target);
        Assert.Single(await target.ArtimationAuditEvents.Where(x=>x.EventType=="artimation.run.admitted").ToArrayAsync());
    }
    [Theory]
    [InlineData("grant-inactive")][InlineData("grant-revoked")][InlineData("grant-expired")][InlineData("grant-future")]
    [InlineData("grant-user")][InlineData("grant-target")][InlineData("grant-actor")][InlineData("grant-path")]
    [InlineData("grant-designation")][InlineData("grant-scope")][InlineData("relationship-inactive")][InlineData("relationship-expired")]
    [InlineData("relationship-direction")][InlineData("role-remap")]
    public async Task Future_child_admission_reloads_the_exact_original_grant_and_relationship(string mutation)
    {
        await using var f=await ArtimationRunBatchFixture.CreateAsync();await f.CreateBatchAsync();await f.Creator.MutateAsync(mutation);
        Assert.Equal(1,await f.Service.SweepAsync(f.Options,default));await f.AssertRunsAsync(0);
        await using var central=f.Creator.Source.OpenControl();Assert.Equal("Blocked",(await central.ArtimationRunBatchItems.SingleAsync()).Outcome);
    }
    [Fact]
    public async Task Revoked_child_permission_cannot_be_supplied_by_owner_bulk_permissions()
    {
        await using var f=await ArtimationRunBatchFixture.CreateAsync();await f.CreateBatchAsync();await f.Creator.RemovePermissionAsync(ArtyPermissions.Artimation.Collection.Collect);
        await f.Service.SweepAsync(f.Options,default);await f.AssertRunsAsync(0);
    }
    [Fact]
    public async Task A_different_target_failure_does_not_redirect_or_prevent_the_valid_child()
    {
        await using var f=await ArtimationRunBatchFixture.CreateAsync();await f.AddForeignGrantAsync();
        var state=await f.CreateBatchAsync("independent",f.Selection with{TargetOrganizationId=f.Creator.Source.ForeignTarget});
        Assert.Equal(2,await f.Service.SweepAsync(f.Options,default));var result=await f.Service.GetAsync(f.Owner,state.Id,f.Current);
        Assert.Equal("Queued",result.Items.Single(x=>x.TargetOrganizationId==f.Target).Outcome);
        Assert.Equal("Blocked",result.Items.Single(x=>x.TargetOrganizationId==f.Creator.Source.ForeignTarget).Outcome);await f.AssertRunsAsync(1);
    }
    [Fact]
    public async Task Cancellation_stops_future_children_and_does_not_cancel_already_committed_target_runs()
    {
        await using var f=await ArtimationRunBatchFixture.CreateAsync();var before=await f.CreateBatchAsync("cancel-before");
        var cancelled=await f.Service.CancelAsync(f.Owner,before.Id,before.ConcurrencyToken,f.Current);Assert.True(cancelled.Cancelled);
        await f.Service.SweepAsync(f.Options,default);await f.AssertRunsAsync(0);
        var after=await f.CreateBatchAsync("cancel-after");await f.Service.SweepAsync(f.Options,default);await f.AssertRunsAsync(1);
        await f.Service.CancelAsync(f.Owner,after.Id,after.ConcurrencyToken,f.Current);await f.AssertRunsAsync(1);
    }
    [Fact]
    public async Task Lost_central_observation_recovers_exact_committed_child_after_source_and_grant_retirement()
    {
        await using var f=await ArtimationRunBatchFixture.CreateAsync();var state=await f.CreateBatchAsync();var selected=await f.ReadAsync(state.Id);
        await using(var db=f.Creator.Source.Open())await f.Admission.AdmitBulkAsync(db,selected.Batch,selected.Item,f.Creator.Authority,default);
        await f.Creator.MutateAsync("grant-revoked");await using(var db=f.Creator.Source.OpenControl())
        {(await db.ApplicationUserSyncSources.SingleAsync(x=>x.Id==f.Creator.Source.SourceId)).CurrentVersionNumber=2;await db.SaveChangesAsync();}
        await f.Service.SweepAsync(f.Options,default);await f.AssertRunsAsync(1);
        await using var central=f.Creator.Source.OpenControl();Assert.Equal("Queued",(await central.ArtimationRunBatchItems.SingleAsync()).Outcome);
    }
    [Theory]
    [InlineData("bulk")][InlineData("collect")]
    public async Task Revoked_owner_bulk_baseline_blocks_future_children_without_borrowing_client_grant_permissions(string remove)
    {
        await using var f=await ArtimationRunBatchFixture.CreateAsync();await f.CreateBatchAsync();
        await using(var db=f.Creator.Source.OpenControl())
        {
            var role=await db.OrganizationMemberships.Where(x=>x.Id==f.Creator.MembershipId).Select(x=>x.RoleId).SingleAsync();
            var permission=remove=="bulk"?ArtyPermissions.Artimation.Collection.BulkCollect:ArtyPermissions.Artimation.Collection.Collect;
            db.RolePermissions.Remove(await db.RolePermissions.Include(x=>x.Permission).SingleAsync(x=>x.RoleId==role && x.Permission.Name==permission));await db.SaveChangesAsync();
        }
        await f.Service.SweepAsync(f.Options,default);await f.AssertRunsAsync(0);
    }
    [Fact]
    public async Task Batch_collection_does_not_require_schedule_management_authority()
    {
        await using var f=await ArtimationRunBatchFixture.CreateAsync();
        foreach(var permission in new[]{ArtyPermissions.Artimation.Schedule.Manage,ArtyPermissions.Artimation.Schedule.Pause,ArtyPermissions.Artimation.Schedule.Resume})
            await f.Creator.RemovePermissionAsync(permission);
        await f.CreateBatchAsync();await f.Service.SweepAsync(f.Options,default);await f.AssertRunsAsync(1);
    }
    [Fact]
    public async Task Ambiguous_applicable_delegations_cannot_be_silently_chosen_by_batch_creation()
    {
        await using var f=await ArtimationRunBatchFixture.CreateAsync();
        await using(var db=f.Creator.Source.OpenControl())
        {
            var original=await db.ThirdPartyAccessGrants.AsNoTracking().SingleAsync(x=>x.Id==f.Creator.Current.AccessGrantId);
            original.Id=Guid.NewGuid();db.Add(original);await db.SaveChangesAsync();
        }
        await Assert.ThrowsAnyAsync<Exception>(()=>f.CreateBatchAsync());await f.AssertRunsAsync(0);
    }
}
