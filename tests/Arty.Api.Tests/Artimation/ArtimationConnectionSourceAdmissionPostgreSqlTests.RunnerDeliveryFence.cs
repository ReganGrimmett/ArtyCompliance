using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;
using Arty.Application.Artimation.Scripts;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationConnectionSourceAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_prepared_provider_script_publication_fence_blocks_supported_retirement_through_final_authority_await() =>
        RunProviderScriptAsync(async (f, ct) =>
        {
            var before = await ProviderTargetHistoryAsync(f, ct);
            await using var target = f.OpenTarget();
            var prepared = await f.Binder.BindAsync(target, f.Lease, f.Request, ct);
            var fenceSource = (IArtimationPublishedScriptDeliveryFenceSource)f.Resolver;
            var fence = await fenceSource.AcquireDeliveriesAsync(target, f.Target, f.Lease, [prepared], ct);
            Task<ArtimationScriptDefinitionState>? retirement = null;
            await using var writer = await f.OpenOwnerConnectionAsync(ct);
            await using var owner = new TenantDbContext(new DbContextOptionsBuilder<TenantDbContext>().UseNpgsql(writer).Options);
            try
            {
                var definition = await owner.ArtimationScriptDefinitions.AsNoTracking().SingleAsync(value => value.Id == f.Script.ScriptDefinitionId, ct);
                retirement = new ArtimationScriptTenantService(owner, f.Protector).RetireAsync(
                    new(definition.Id, definition.ConcurrencyToken, f.OwnerActor), ct);
                await f.Source.WaitForBlockingAsync(writer.ProcessID, ct);
                Assert.False(retirement.IsCompleted); Assert.Equal(f.Owner, fence.OwnerOrganizationId);
                // This actual central roundtrip represents the final joined operation-authority await while the
                // private metadata fence is retained. Signed transport composition is covered in separate Program tests.
                await using (var central = f.Source.OpenControl())
                    Assert.Equal(2, await central.Organizations.CountAsync(value => value.IsActive && (value.Id == f.Target || value.Id == f.Owner), ct));
                fence.RequireReturnTime(); Assert.False(retirement.IsCompleted);
                Assert.Equal(1, f.Protector.UnprotectCalls); Assert.Equal(1, f.Secrets.Calls);
            }
            finally { await fence.DisposeAsync(); }
            Assert.NotNull(retirement); await retirement!.WaitAsync(TimeSpan.FromSeconds(15), ct);
            await using var restart = f.OpenTarget();
            var denied = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
                fenceSource.AcquireDeliveriesAsync(restart, f.Target, f.Lease, [prepared], ct));
            Assert.Equal(409, denied.StatusCode); Assert.Equal("artimation.script.runtime.source_authority_invalid", denied.Code);
            Assert.Equal(1, f.Protector.UnprotectCalls); Assert.Equal(1, f.Secrets.Calls);
            Assert.Equal(before, await ProviderTargetHistoryAsync(f, ct));
            await AssertProviderPrivatePayloadNotPersistedAsync(f, ct);
        });

    [Fact]
    public Task PostgreSql_prepared_provider_script_fence_rechecks_retirement_without_redecrypt_or_secret_lookup() =>
        RunProviderScriptAsync(async (f, ct) =>
        {
            var before = await ProviderTargetHistoryAsync(f, ct);
            await using var target = f.OpenTarget();
            var prepared = await f.Binder.BindAsync(target, f.Lease, f.Request, ct);
            await f.RetireAsync(f.Script.ScriptDefinitionId, ct);
            var denied = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
                ((IArtimationPublishedScriptDeliveryFenceSource)f.Resolver).AcquireDeliveriesAsync(target, f.Target, f.Lease, [prepared], ct));
            Assert.Equal(409, denied.StatusCode); Assert.Equal("artimation.script.runtime.source_authority_invalid", denied.Code);
            Assert.Equal(1, f.Protector.UnprotectCalls); Assert.Equal(1, f.Secrets.Calls);
            Assert.Equal(before, await ProviderTargetHistoryAsync(f, ct));
            await AssertProviderPrivatePayloadNotPersistedAsync(f, ct);
        });
}