using System.Security.Claims;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Authentication;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Administration;

public sealed class ProvisionedEntraIdentityResolverTests
{
    [Fact]
    public async Task First_valid_sign_in_binds_real_application_subject_once()
    {
        await using var f = await Fixture.Create();
        var resolved = await f.Resolve("real-app-subject");
        Assert.NotNull(resolved);
        Assert.Equal(f.User.Id, resolved.Id);
        var identity = await f.Db.UserExternalIdentities.AsNoTracking().SingleAsync();
        Assert.Equal("real-app-subject", identity.Subject);
        Assert.NotNull(identity.UpdatedAtUtc);
    }

    [Fact]
    public async Task Subsequent_sign_in_uses_exact_subject_mapping()
    {
        await using var f = await Fixture.Create();
        Assert.NotNull(await f.Resolve("stable-subject"));
        f.Db.ChangeTracker.Clear();
        Assert.NotNull(await f.Resolve("stable-subject"));
        Assert.Equal("stable-subject", (await f.Db.UserExternalIdentities.AsNoTracking().SingleAsync()).Subject);
    }

    [Fact]
    public async Task Wrong_directory_object_cannot_claim_pending_identity()
    {
        await using var f = await Fixture.Create();
        Assert.Null(await f.Resolve("subject", objectId: Guid.NewGuid()));
        Assert.True(ProvisionedEntraIdentitySubject.IsPending(
            (await f.Db.UserExternalIdentities.AsNoTracking().SingleAsync()).Subject));
    }

    [Fact]
    public async Task Wrong_tenant_cannot_claim_pending_identity()
    {
        await using var f = await Fixture.Create();
        Assert.Null(await f.Resolve("subject", tenantId: Guid.NewGuid()));
    }

    [Fact]
    public async Task Bound_identity_is_never_rebound_to_a_different_subject()
    {
        await using var f = await Fixture.Create();
        Assert.NotNull(await f.Resolve("first-subject"));
        f.Db.ChangeTracker.Clear();
        Assert.Null(await f.Resolve("different-subject"));
        Assert.Equal("first-subject", (await f.Db.UserExternalIdentities.AsNoTracking().SingleAsync()).Subject);
    }

    [Fact]
    public async Task Reserved_pending_subject_from_token_is_rejected()
    {
        await using var f = await Fixture.Create();
        Assert.Null(await f.Resolve(ProvisionedEntraIdentitySubject.Create(f.TenantId, f.ObjectId)));
    }

    [Fact]
    public async Task Inactive_canonical_user_cannot_complete_pending_binding()
    {
        await using var f = await Fixture.Create(active: false);
        Assert.Null(await f.Resolve("subject"));
        Assert.True(ProvisionedEntraIdentitySubject.IsPending(
            (await f.Db.UserExternalIdentities.AsNoTracking().SingleAsync()).Subject));
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public ArtyDbContext Db { get; }
        public User User { get; }
        public Guid TenantId { get; } = Guid.NewGuid();
        public Guid ObjectId { get; } = Guid.NewGuid();
        public string Issuer => $"https://login.microsoftonline.com/{TenantId:D}/v2.0";
        private Fixture(bool active)
        {
            Db = new(new DbContextOptionsBuilder<ArtyDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
            User = new() { Id = Guid.NewGuid().ToString(), DisplayName = "Provisioned", IsActive = active };
            Db.AddRange(User, new UserExternalIdentity {
                User = User, UserId = User.Id, ProviderType = IdentityProviderType.MicrosoftEntra,
                Issuer = Issuer, Subject = ProvisionedEntraIdentitySubject.Create(TenantId, ObjectId),
                ExternalTenantId = TenantId.ToString("D"), ExternalObjectId = ObjectId.ToString("D") });
        }
        public static async Task<Fixture> Create(bool active = true)
        {
            var value = new Fixture(active);
            await value.Db.SaveChangesAsync();
            return value;
        }
        public Task<User?> Resolve(string subject, Guid? tenantId = null, Guid? objectId = null)
        {
            var principal = new ClaimsPrincipal(new ClaimsIdentity(new[] {
                new Claim("sub", subject),
                new Claim("tid", (tenantId ?? TenantId).ToString("D")),
                new Claim("oid", (objectId ?? ObjectId).ToString("D")) }, "EntraBearer"));
            var resolver = new EntraPrincipalResolver(new ExternalIdentityResolver(Db), Db);
            return resolver.ResolveUserAsync(principal, Issuer);
        }
        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}
