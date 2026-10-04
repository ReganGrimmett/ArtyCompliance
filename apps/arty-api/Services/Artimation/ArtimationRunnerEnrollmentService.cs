using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Arty.Api.Services.Artimation;

public sealed record EnrollArtimationRunnerWorkloadCommand(
    ArtimationRunnerRegistrationDraft Registration, string AuthorityProfileKey, string Issuer,
    Guid TenantId, Guid ServicePrincipalObjectId, Guid ApplicationId, Guid? ExpectedRegistrationToken = null);
public sealed record ArtimationRunnerEnrollmentState(Guid WorkloadBindingId, Guid WorkloadConcurrencyToken,
    bool WorkloadEnabled, ArtimationRunnerDescriptor Registration);

public sealed class ArtimationRunnerEnrollmentService(
    ArtyDbContext db, ArtimationRunnerRegistryService registry, IOptions<ArtimationRunnerAuthenticationOptions> options)
{
    public async Task<ArtimationRunnerEnrollmentState> EnrollAsync(Guid organizationId,
        EnrollArtimationRunnerWorkloadCommand command, ActiveSecurityContext? current,
        CancellationToken cancellationToken = default)
    {
        RequireAdministrator(current, organizationId);
        RequireCleanUnitOfWork();
        ArgumentNullException.ThrowIfNull(command);
        var configured = options.Value;
        if (!configured.Enabled || !configured.IsValid()) throw Unavailable();
        if (command.AuthorityProfileKey != configured.AuthorityProfileKey ||
            !configured.AllowsIssuer(command.Issuer, command.TenantId) ||
            command.ServicePrincipalObjectId == Guid.Empty || command.ApplicationId == Guid.Empty)
            throw Invalid();
        ArtimationRunnerRegistrationDraft draft;
        try { draft = ArtimationOrchestrationRules.NormalizeRunnerRegistration(command.Registration); }
        catch (ArgumentException) { throw Invalid(); }
        if (draft.ScopeOrganizationId != organizationId ||
            draft.ScopeType is not (ArtimationRunnerScopes.Organization or ArtimationRunnerScopes.Provider) ||
            draft.ProtocolVersion != ArtimationProtocol.CurrentVersion)
            throw Denied();

        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(cancellationToken) : null;
        try
        {
            await RequireOrganizationAsync(organizationId, cancellationToken);
            var candidates = await db.OrganizationIdentityProviders.AsNoTracking().Where(value =>
                value.OrganizationId == organizationId && value.ProviderType == IdentityProviderType.MicrosoftEntra &&
                value.IsEnabled && value.ExternalTenantId == command.TenantId.ToString("D") && value.Issuer == command.Issuer)
                .Take(2).ToArrayAsync(cancellationToken);
            if (candidates.Length != 1) throw Denied();
            var provider = db.Database.IsRelational()
                ? await db.OrganizationIdentityProviders.FromSqlInterpolated($"SELECT * FROM organization_identity_providers WHERE \"Id\" = {candidates[0].Id} FOR SHARE")
                    .AsNoTracking().SingleAsync(cancellationToken)
                : candidates[0];
            if (!provider.IsEnabled || provider.OrganizationId != organizationId ||
                provider.ExternalTenantId != command.TenantId.ToString("D") || provider.Issuer != command.Issuer)
                throw Denied();
            var existing = await db.ArtimationRunnerRegistrations.SingleOrDefaultAsync(value =>
                value.RunnerInstanceId == draft.RunnerInstanceId, cancellationToken);
            if (existing is not null)
            {
                await db.Entry(existing).ReloadAsync(cancellationToken);
                if (existing.ScopeOrganizationId != organizationId || existing.ScopeType != draft.ScopeType ||
                    existing.RunnerType != draft.RunnerType)
                    throw Denied();
            }
            else if (command.ExpectedRegistrationToken.HasValue)
                throw Conflict("registration.concurrency");
            var activeBinding = existing is null ? null : await db.ArtimationRunnerWorkloadBindings.AsNoTracking()
                .SingleOrDefaultAsync(value => value.RunnerRegistrationId == existing.Id && value.IsEnabled, cancellationToken);
            if (activeBinding is not null && db.Database.IsRelational())
            {
                var expectedBindingToken = activeBinding.ConcurrencyToken;
                activeBinding = await db.ArtimationRunnerWorkloadBindings.FromSqlInterpolated(
                    $"SELECT * FROM artimation_runner_workload_bindings WHERE \"Id\" = {activeBinding.Id} FOR SHARE")
                    .AsNoTracking().SingleOrDefaultAsync(cancellationToken);
                if (activeBinding is null || !activeBinding.IsEnabled || activeBinding.DisabledAtUtc.HasValue ||
                    activeBinding.ConcurrencyToken != expectedBindingToken)
                    throw Conflict("workload.concurrency");
            }
            if (activeBinding is not null && (activeBinding.AuthorityProfileKey != command.AuthorityProfileKey ||
                activeBinding.Issuer != command.Issuer || activeBinding.TenantId != command.TenantId ||
                activeBinding.ServicePrincipalObjectId != command.ServicePrincipalObjectId || activeBinding.ApplicationId != command.ApplicationId ||
                activeBinding.OrganizationIdentityProviderId != provider.Id))
                throw Conflict("workload.identity_conflict");
            var existingRegistrationId = existing?.Id ?? Guid.Empty;
            var duplicatePrincipal = await db.ArtimationRunnerWorkloadBindings.AsNoTracking().AnyAsync(value =>
                value.IsEnabled && value.Issuer == command.Issuer && value.TenantId == command.TenantId &&
                value.ServicePrincipalObjectId == command.ServicePrincipalObjectId && value.ApplicationId == command.ApplicationId &&
                value.RunnerRegistrationId != existingRegistrationId, cancellationToken);
            if (duplicatePrincipal) throw Conflict("workload.identity_conflict");
            var runner = await registry.RegisterOrUpdateAsync(draft, command.ExpectedRegistrationToken, cancellationToken);
            var binding = activeBinding;
            if (binding is null)
            {
                binding = new ArtimationRunnerWorkloadBinding
                {
                    RunnerRegistrationId = runner.Id, OrganizationIdentityProviderId = provider.Id,
                    AuthorityProfileKey = command.AuthorityProfileKey, Issuer = command.Issuer,
                    TenantId = command.TenantId, ServicePrincipalObjectId = command.ServicePrincipalObjectId,
                    ApplicationId = command.ApplicationId
                };
                db.ArtimationRunnerWorkloadBindings.Add(binding);
            }
            AppendAudit(current!, binding, activeBinding is null ? "artimation.runner.workload_enrolled" : "artimation.runner.registration_updated");
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return new(binding.Id, binding.ConcurrencyToken, binding.IsEnabled, runner);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            throw Conflict("registration.concurrency");
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException postgres &&
            postgres.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            db.ChangeTracker.Clear();
            throw Conflict("workload.identity_conflict");
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<ArtimationRunnerEnrollmentState> DisableAsync(Guid organizationId, Guid runnerInstanceId,
        Guid expectedWorkloadToken, ActiveSecurityContext? current, CancellationToken cancellationToken = default)
    {
        RequireAdministrator(current, organizationId);
        RequireCleanUnitOfWork();
        if (runnerInstanceId == Guid.Empty || expectedWorkloadToken == Guid.Empty) throw Invalid();
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(cancellationToken) : null;
        try
        {
            var runner = await registry.GetAsync(runnerInstanceId, cancellationToken);
            if (runner is null || runner.ScopeOrganizationId != organizationId ||
                runner.ScopeType is not (ArtimationRunnerScopes.Organization or ArtimationRunnerScopes.Provider))
                throw Denied();
            var binding = await db.ArtimationRunnerWorkloadBindings.SingleOrDefaultAsync(value =>
                value.RunnerRegistrationId == runner.Id && value.IsEnabled, cancellationToken) ?? throw Denied();
            await db.Entry(binding).ReloadAsync(cancellationToken);
            if (!binding.IsEnabled || binding.DisabledAtUtc.HasValue || binding.ConcurrencyToken != expectedWorkloadToken)
                throw Conflict("workload.concurrency");
            binding.IsEnabled = false;
            binding.DisabledAtUtc = DateTime.UtcNow;
            binding.ConcurrencyToken = Guid.NewGuid();
            AppendAudit(current!, binding, "artimation.runner.workload_disabled");
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return new(binding.Id, binding.ConcurrencyToken, false, runner);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            throw Conflict("workload.concurrency");
        }
        catch { db.ChangeTracker.Clear(); throw; }
    }

    public static void RequireAdministrator(ActiveSecurityContext? current, Guid organizationId)
    {
        if (organizationId == Guid.Empty || current is null || current.UserId == Guid.Empty ||
            current.TargetOrganizationId != organizationId || current.ActorOrganizationId != organizationId ||
            current.AccessPath != AccessPath.DirectMember || current.AccessGrantId.HasValue || current.AssessmentId.HasValue ||
            !ArtimationPermissionCatalog.IsGranted(current.Permissions, ArtyPermissions.Artimation.Runner.Admin))
            throw Denied();
    }

    private async Task RequireOrganizationAsync(Guid organizationId, CancellationToken cancellationToken)
    {
        var organization = db.Database.IsRelational()
            ? await db.Organizations.FromSqlInterpolated($"SELECT * FROM organizations WHERE \"Id\" = {organizationId} FOR SHARE")
                .AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            : await db.Organizations.AsNoTracking().SingleOrDefaultAsync(value => value.Id == organizationId, cancellationToken);
        if (organization is null || !organization.IsActive) throw Denied();
    }

    private void RequireCleanUnitOfWork()
    {
        if (!ReferenceEquals(db, registry.ControlPlaneDb) || db.ChangeTracker.HasChanges())
            throw Conflict("unit_of_work_dirty");
        if (db.Database.CurrentTransaction is not null) throw Conflict("transaction_conflict");
    }

    private void AppendAudit(ActiveSecurityContext current, ArtimationRunnerWorkloadBinding binding, string eventType) =>
        db.SecurityAuditEvents.Add(new SecurityAuditEvent
        {
            EventType = eventType, Outcome = "Succeeded", UserId = current.UserId.ToString(),
            TargetOrganizationId = current.TargetOrganizationId, ActorOrganizationId = current.ActorOrganizationId,
            AccessPath = current.AccessPath.ToString(), Permission = ArtyPermissions.Artimation.Runner.Admin,
            Reason = $"RunnerRegistrationId={binding.RunnerRegistrationId};WorkloadBindingId={binding.Id}"
        });

    private static ArtimationRunnerWorkloadException Invalid() => new(StatusCodes.Status400BadRequest,
        "artimation.runner.enrollment.invalid", "Runner workload enrollment identifiers and approved policy are invalid.");
    private static ArtimationRunnerWorkloadException Denied() => ArtimationRunnerWorkloadIdentityResolver.Denied();
    private static ArtimationRunnerWorkloadException Conflict(string suffix) => new(StatusCodes.Status409Conflict,
        "artimation.runner." + suffix, "Runner registration or workload enrollment changed or conflicts with existing authority.");
    private static ArtimationRunnerWorkloadException Unavailable() => new(StatusCodes.Status503ServiceUnavailable,
        "artimation.runner.workload.unavailable", "Runner workload authentication is not available.");
}