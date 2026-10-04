using System.Data.Common;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Services.Artimation;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationPersistedActorAuthorityBoundedBoundaryTests
{
    private sealed class RejectDatabaseUse : DbConnectionInterceptor
    {
        private int _opens;
        public int Opens => Volatile.Read(ref _opens);
        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(DbConnection connection,
            ConnectionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _opens);
            throw new InvalidOperationException("A rejected guard must not open any database connection.");
        }
        public override InterceptionResult ConnectionOpening(DbConnection connection, ConnectionEventData eventData,
            InterceptionResult result)
        {
            Interlocked.Increment(ref _opens);
            throw new InvalidOperationException("A rejected guard must not open any database connection.");
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Bounded_deadline_from_enumerable_or_foreign_context_is_denied_before_SQL_and_preserves_caller_work(
        bool delegated, bool foreignContext)
    {
        var gate = new RejectDatabaseUse();
        // No database exists or is contacted. The provider is real, and attempted connection use fails this test.
        var options = new DbContextOptionsBuilder<ArtyDbContext>()
            .UseNpgsql("Host=localhost;Database=synthetic_actor_guard_boundary;Username=synthetic_actor")
            .AddInterceptors(gate).Options;
        await using var db = new ArtyDbContext(options);
        await using var other = new ArtyDbContext(options);
        var target = Guid.NewGuid();
        var pendingCaller = new Organization { Id = target, Name = "Unsaved caller organization", Slug = "unsaved-caller" };
        var otherCaller = new Organization { Name = "Unsaved foreign context", Slug = "unsaved-foreign" };
        db.Organizations.Add(pendingCaller); other.Organizations.Add(otherCaller);
        var saves = 0; var foreignSaves = 0;
        db.SavingChanges += (_, _) => saves++;
        other.SavingChanges += (_, _) => foreignSaves++;
        var selection = new ArtimationPersistedActorSelection(Guid.NewGuid(), delegated ? Guid.NewGuid() : target,
            target, null, delegated ? nameof(AccessPath.ProviderDelegated) : nameof(AccessPath.DirectMember),
            delegated ? nameof(AccessDesignation.Consultant) : null, delegated ? Guid.NewGuid() : null);
        // The identifier predicate is valid and belongs to this exact context; only the deadline provider is substituted.
        var authorityIds = db.Organizations.Where(value => value.Id == target && value.IsActive).Select(value => value.Id);
        IQueryable<DateTime> deadlines = foreignContext
            ? other.Organizations.Where(value => value.Id == target && value.IsActive).Select(value => value.CreatedAtUtc.AddDays(1))
            : new[] { DateTime.UtcNow.AddDays(1) }.AsQueryable();

        var result = await ArtimationPersistedActorAuthorityReader.ReadBoundedGuardedAtAsync(db, selection,
            DateTime.UtcNow, authorityIds, deadlines);

        Assert.Null(result);
        Assert.Equal(0, gate.Opens);
        Assert.Equal(0, saves); Assert.Equal(0, foreignSaves);
        var entry = Assert.Single(db.ChangeTracker.Entries<Organization>());
        Assert.Same(pendingCaller, entry.Entity); Assert.Equal(EntityState.Added, entry.State);
        Assert.Equal("Unsaved caller organization", entry.Entity.Name);
        var foreignEntry = Assert.Single(other.ChangeTracker.Entries<Organization>());
        Assert.Same(otherCaller, foreignEntry.Entity); Assert.Equal(EntityState.Added, foreignEntry.State);
        Assert.Equal("Unsaved foreign context", foreignEntry.Entity.Name);
        Assert.Null(db.Database.CurrentTransaction); Assert.Null(other.Database.CurrentTransaction);
    }
}