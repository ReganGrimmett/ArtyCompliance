using Arty.Api.Data;
using Arty.Api.Services;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Arty.Api.Tests.Security;

public sealed class TenantDbContextResolverTests
{
    [Fact]
    public async Task CreateAsync_WithoutActiveSecurityContext_RejectsAccess()
    {
        await using var db = CreateControlPlaneDb();

        var resolver = new TenantDbContextResolver(
            db,
            CreateConfiguration(),
            new TestSecurityContext(null));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => resolver.CreateAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task CreateAsync_ForDifferentOrganization_RejectsCrossTenantAccess()
    {
        await using var db = CreateControlPlaneDb();

        var activeOrganizationId = Guid.NewGuid();
        var requestedOrganizationId = Guid.NewGuid();

        var context = new ActiveSecurityContext(
            UserId: Guid.NewGuid(),
            TargetOrganizationId: activeOrganizationId,
            ActorOrganizationId: activeOrganizationId,
            AssessmentId: null,
            AccessPath: AccessPath.DirectMember,
            Designation: null,
            AccessGrantId: null,
            Permissions: new HashSet<string>());

        var resolver = new TenantDbContextResolver(
            db,
            CreateConfiguration(),
            new TestSecurityContext(context));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => resolver.CreateAsync(requestedOrganizationId));
    }

    private static ArtyDbContext CreateControlPlaneDb()
    {
        var options =
            new DbContextOptionsBuilder<ArtyDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

        return new ArtyDbContext(options);
    }

    private static IConfiguration CreateConfiguration() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "Host=localhost;Database=arty_test"
            })
            .Build();

    private sealed class TestSecurityContext
        : ICurrentSecurityContext
    {
        private readonly ActiveSecurityContext? _context;

        public TestSecurityContext(
            ActiveSecurityContext? context)
        {
            _context = context;
        }

        public Task<ActiveSecurityContext?> GetCurrentAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_context);
        }
    }
}
