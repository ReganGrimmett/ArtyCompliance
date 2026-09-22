using System.Reflection;
using Arty.Api.Data;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Endpoints;
using Arty.Api.Services.Administration;
using Arty.Api.Services.Authentication;
using Arty.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Administration;

public sealed class ApplicationUserSynchronizationContractTests
{
    [Fact]
    public void Run_and_principal_storage_are_target_scoped_and_idempotent()
    {
        using var db = new ArtyDbContext(new DbContextOptionsBuilder<ArtyDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var run = db.Model.FindEntityType(typeof(ApplicationUserSyncRun))!;
        Assert.Contains(run.GetIndexes(), index => index.IsUnique &&
            index.Properties.Select(value => value.Name).SequenceEqual(new[] { "SourceId", "IdempotencyKey" }));
        Assert.Contains(run.GetForeignKeys(), key => key.PrincipalEntityType.ClrType == typeof(ApplicationUserSyncSource));
        var principal = db.Model.FindEntityType(typeof(ApplicationUserSyncManagedPrincipal))!;
        Assert.Contains(principal.GetIndexes(), index => index.IsUnique &&
            index.Properties.Select(value => value.Name).SequenceEqual(new[] { "SourceId", "DirectoryObjectId" }));
        Assert.Contains(principal.GetIndexes(), index => index.IsUnique &&
            index.Properties.Select(value => value.Name).SequenceEqual(new[] { "SourceId", "UserId" }));
    }

    [Fact]
    public void Synchronization_routes_require_both_user_permissions()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddScoped<ApplicationUserSynchronizationService>(_ => null!);
        using var app = builder.Build();
        app.MapApplicationUserSynchronizationEndpoints();
        var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(value => value.Endpoints).ToArray();
        Assert.Equal(3, endpoints.Length);
        foreach (var endpoint in endpoints)
        {
            var authorization = endpoint.Metadata.OfType<IAuthorizeData>().ToArray();
            Assert.Contains(authorization, value => value.Policy == ArtyPermissions.Users.View);
            Assert.Contains(authorization, value => value.Policy == ArtyPermissions.Users.Manage);
        }
    }

    [Fact]
    public void Sync_request_contains_no_client_assignment_snapshot_or_role_mapping()
    {
        var properties = typeof(SynchronizeApplicationUsersRequest).GetProperties()
            .Select(value => value.Name).OrderBy(value => value).ToArray();
        Assert.Equal(new[] { "ExpectedSourceConcurrencyToken", "IdempotencyKey", "Reason" }, properties);
    }

    [Fact]
    public void Pending_subject_is_deterministic_and_namespaced()
    {
        var tenant = Guid.NewGuid();
        var user = Guid.NewGuid();
        var first = ProvisionedEntraIdentitySubject.Create(tenant, user);
        Assert.Equal(first, ProvisionedEntraIdentitySubject.Create(tenant, user));
        Assert.StartsWith(ProvisionedEntraIdentitySubject.Prefix, first, StringComparison.Ordinal);
        Assert.True(ProvisionedEntraIdentitySubject.IsExpected(first, tenant, user));
    }

    [Fact]
    public void Pending_subject_requires_non_empty_identifiers()
    {
        Assert.Throws<ArgumentException>(() => ProvisionedEntraIdentitySubject.Create(Guid.Empty, Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() => ProvisionedEntraIdentitySubject.Create(Guid.NewGuid(), Guid.Empty));
    }

    [Theory]
    [InlineData("Running")]
    [InlineData("Succeeded")]
    [InlineData("Failed")]
    public void Run_statuses_are_bounded_known_values(string value)
    {
        Assert.Contains(value, new[] { ApplicationUserSyncRunStatuses.Running,
            ApplicationUserSyncRunStatuses.Succeeded, ApplicationUserSyncRunStatuses.Failed });
    }
}
