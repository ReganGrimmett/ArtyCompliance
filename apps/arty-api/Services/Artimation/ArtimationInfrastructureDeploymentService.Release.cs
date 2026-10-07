using Arty.Application.Artimation.Orchestration;
using Arty.Application.Deployment;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Deployment;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed record ArtimationRunnerReleasePlan(Guid TargetOrganizationId, Guid DeploymentId, string RunnerType,
    int RunnerCount, string CurrentVersion, string ReleaseVersion, bool CanUpdate, string ReviewFingerprint,
    IReadOnlyList<ArtimationInfrastructureRequirement> Requirements);

public sealed partial class ArtimationInfrastructureDeploymentService
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    internal sealed record ReleaseReceipt(string BundleDirectory, string ManifestFingerprint, bool Verified = false);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    private sealed record ReleaseJournal(Guid TargetOrganizationId, Guid DeploymentId, string RunnerType,
        string ReviewFingerprint, ArtimationRunnerDeploymentOptions Previous, ArtimationRunnerDeploymentOptions Next,
        ReleaseReceipt? PreviousRelease, ReleaseReceipt NextRelease, EnrollmentReceipt PreviousEnrollment, Guid RegistrationToken, DateTime CreatedAtUtc);
    private sealed record ReleaseContext(ArtimationInfrastructureRunnerSlot Slot, string Directory, ArtimationRunnerDeploymentOptions Previous,
        ArtimationRunnerDeploymentOptions Next, ReleaseReceipt Release, ArtimationRunnerRegistration Runner,
        string Fingerprint, ReleaseJournal? Journal);

    public async Task<ArtimationRunnerReleasePlan> PlanRunnerReleaseAsync(Guid target, Guid deploymentId, string type, CancellationToken ct)
    {
        await RequireAsync(target, new(false,false,false), false, ct);
        RequireReleaseHost(type);
        var contexts = await ReadReleaseContextsAsync(target, deploymentId, type, ct);
        var requirements = new List<ArtimationInfrastructureRequirement>();
        var runnerIds = contexts.Select(context => context.Runner.RunnerInstanceId).ToArray();
        var capacity = await control.ArtimationRunnerCapacityLeases.AsNoTracking().AnyAsync(value =>
            runnerIds.Contains(value.RunnerInstanceId) && value.ReleasedAtUtc == null, ct);
        requirements.Add(new("Capacity safety", capacity ? "BLOCKED" : "READY",
            capacity ? "An unreleased execution, authoring or recording capacity lease must settle before updating." : $"No unreleased capacity lease exists across {contexts.Count} server-managed runner instance(s); update repeats this check under each registration lock."));
        var idle = true;
        foreach (var context in contexts)
        {
            try
            {
                await using var selectors = await OpenReleaseSelectorsAsync(context, ct);
                if (selectors.Snapshot.Targets.Any(value => value.Phase != ArtimationRunnerSelectorRules.Idle)) idle = false;
            }
            catch (ArtimationRunnerHostException) { idle = false; }
        }
        requirements.Add(new("Stopped and idle runner", idle ? "READY" : "BLOCKED",
            idle ? $"Exclusive local state is available and all {contexts.Count} durable runner selector(s) are idle." : "At least one runner is operating or has unresolved durable state. The update will not stop work, reset selectors or discard recovery state."));
        var changed = contexts.Any(context => context.Journal is not null || !Equivalent(context.Previous,context.Next));
        requirements.Add(new("Approved release", changed ? "READY" : "BLOCKED",
            changed ? $"Reviewed server-installed native release for all {contexts.Count} {type} runner instance(s); existing workload identities and target scope are retained." : $"All {contexts.Count} {type} runner instance(s) already use the approved release."));
        requirements.Add(new("Configuration verification", "ACTION REQUIRED", "After update, Test configuration must verify a fresh authenticated heartbeat and selected storage. Installation alone is not a health result."));
        var currentVersions = contexts.Select(context => context.Previous.Host.ApplicationVersion).Distinct(StringComparer.Ordinal).ToArray();
        var releaseVersions = contexts.Select(context => context.Next.Host.ApplicationVersion).Distinct(StringComparer.Ordinal).ToArray();
        if (releaseVersions.Length != 1) throw Failure(409,"release_package_changed");
        return new(target, deploymentId, type, contexts.Count,
            currentVersions.Length == 1 ? currentVersions[0] : "Mixed installed versions", releaseVersions[0],
            requirements.All(value => value.State != "BLOCKED"), FleetReviewFingerprint(contexts), requirements);
    }

    public async Task<ArtimationInfrastructureDeployment> UpdateRunnerReleaseAsync(Guid target, Guid deploymentId,
        string type, string reviewFingerprint, CancellationToken ct)
    {
        var current = await RequireAsync(target, new(false,false,false), true, ct);
        RequireReleaseHost(type);
        if (!ArtimationGovernanceRules.IsSha256(reviewFingerprint)) throw Failure(400,"release_review_required");
        if (control.ChangeTracker.HasChanges() || control.Database.CurrentTransaction is not null)
            throw Failure(409,"release_unit_of_work_conflict");
        var targetDirectory = Path.Combine(Options.StateDirectory,target.ToString("N")); PrivateDirectory(targetDirectory);
        await using var deploymentLock = new FileStream(Path.Combine(targetDirectory,"deployment.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None);
        var contexts = await ReadReleaseContextsAsync(target, deploymentId, type, ct);
        if (FleetReviewFingerprint(contexts) != reviewFingerprint) throw Failure(409,"release_review_changed");
        var updating = contexts.Where(context => context.Journal is not null || !Equivalent(context.Previous,context.Next)).ToArray();
        if (updating.Length == 0) throw Failure(409,"release_already_installed");
        await using var transaction = control.Database.IsRelational() ? await control.Database.BeginTransactionAsync(ct) : null;
        var runners = new Dictionary<string,ArtimationRunnerRegistration>(StringComparer.OrdinalIgnoreCase);
        var selectors = new List<(ReleaseContext Context,ArtimationRunnerAtomicSelectorStore Store)>();
        try
        {
            // Same row locks as production/test/recording capacity acquisition: no new lease can race fleet admission.
            foreach (var context in contexts)
            {
                var runner = await LockReleaseAuthorityAsync(target, context, ct);
                if (await control.ArtimationRunnerCapacityLeases.AsNoTracking().AnyAsync(value =>
                    value.RunnerInstanceId == runner.RunnerInstanceId && value.ReleasedAtUtc == null, ct)) throw Failure(409,"release_capacity_pending");
                runners.Add(context.Directory,runner);
                var store = await OpenReleaseSelectorsAsync(context, ct);
                selectors.Add((context,store));
                if (store.Snapshot.Targets.Any(value => value.Phase != ArtimationRunnerSelectorRules.Idle)) throw Failure(409,"release_not_idle");
                await RequireAsync(target, new(false,false,false), true, ct);
                if (await ReleaseManifestAsync(context.Release.BundleDirectory,ct)!=context.Release.ManifestFingerprint) throw Failure(409,"release_package_changed");
            }
            if (contexts.Any(context => context.Journal is not null))
            {
                foreach (var item in selectors.Where(item => item.Context.Journal is not null))
                {
                    var journal = item.Context.Journal!;
                    var committed = DetermineCommittedRelease(runners[item.Context.Directory],journal.Previous.Host,journal.Next.Host);
                    await CompleteReleaseFilesAsync(item.Context,item.Store,committed ? journal.Next : journal.Previous,
                        committed ? journal.NextRelease : journal.PreviousRelease,committed ? new EnrollmentReceipt(journal.RegistrationToken,journal.CreatedAtUtc) : journal.PreviousEnrollment,ct);
                }
                if (transaction is not null) await transaction.CommitAsync(ct);
                foreach (var context in contexts.Where(context => context.Journal is not null)) ArchiveReleaseJournal(context.Directory,context.Journal!);
                // Recovery changes the reviewed fleet state; a fresh explicit review is always required.
                throw Failure(409,"release_recovered_previous_review_again");
            }
            var journals = new List<(ReleaseContext Context,ReleaseJournal Journal)>();
            foreach (var context in updating)
            {
                var journal = new ReleaseJournal(target,deploymentId,type,context.Fingerprint,context.Previous,context.Next,
                    ReadInstalledRelease(context.Directory),context.Release,ReadPrivateJson<EnrollmentReceipt>(Path.Combine(context.Directory,"enrollment.json")),Guid.NewGuid(),DateTime.UtcNow);
                AtomicWrite(Path.Combine(context.Directory,"release-update.json"),JsonSerializer.Serialize(journal,Json));
                journals.Add((context,journal));
            }
            foreach (var item in selectors.Where(item => updating.Contains(item.Context)))
            {
                var journal = journals.Single(value => value.Context == item.Context).Journal;
                await CompleteReleaseFilesAsync(item.Context,item.Store,journal.Next,journal.NextRelease,new EnrollmentReceipt(journal.RegistrationToken,journal.CreatedAtUtc),ct);
                var runner = runners[item.Context.Directory];
                runner.ApplicationVersion = journal.Next.Host.ApplicationVersion;
                runner.BuildSha256 = journal.Next.Host.BuildSha256;
                runner.UpdatedAtUtc = journal.CreatedAtUtc;
                runner.ConcurrencyToken = journal.RegistrationToken;
                control.SecurityAuditEvents.Add(new(){EventType="artimation.infrastructure.runner_release_updated",Outcome="Succeeded",
                    UserId=current.UserId.ToString(),TargetOrganizationId=target,ActorOrganizationId=current.ActorOrganizationId,
                    AccessPath=current.AccessPath.ToString(),Permission=ArtyPermissions.Deployment.Manage,
                    Reason=$"DeploymentId={deploymentId};RunnerInstanceId={runner.RunnerInstanceId};RunnerSlot={item.Context.Slot.Slot};ReleaseFingerprint={reviewFingerprint}"});
            }
            await control.SaveChangesAsync(ct);
            if (transaction is not null) await transaction.CommitAsync(ct);
            foreach (var item in journals) ArchiveReleaseJournal(item.Context.Directory,item.Journal);
        }
        finally
        {
            for (var index=selectors.Count-1;index>=0;index--) await selectors[index].Store.DisposeAsync();
        }
        // Release every exclusive state owner before restoring the exact approved fleet.
        foreach (var context in contexts)
            ArtimationDevelopmentRunnerProcesses.Start(target,type,context.Slot.Slot,Path.Combine(context.Release.BundleDirectory,$"Arty.Artimation.{type}Runner.exe"),Path.Combine(context.Directory,"runner.json"));
        return await ReadAsync(target,deploymentId,ct);
    }

    private void RequireReleaseHost(string type)
    {
        if (type is not (ArtimationRunnerTypes.Web or ArtimationRunnerTypes.Windows)) throw Failure(400,"release_type_invalid");
        if (!environment.IsDevelopment() || !OperatingSystem.IsWindows() || !Options.EnableDevelopmentHost ||
            !Path.IsPathFullyQualified(Options.ReleaseBundleDirectory)) throw Failure(409,"release_profile_unavailable");
    }
    private async Task<IReadOnlyList<ReleaseContext>> ReadReleaseContextsAsync(Guid target, Guid id, string type, CancellationToken ct)
    {
        await using var db = await tenants.CreateAsync(target,ct);
        var deployment = await db.TenantDeploymentRequests.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == id && value.TargetOrganizationId == target && value.DeploymentKey.StartsWith("artimation.infrastructure."),ct) ?? throw Failure(404,"not_found");
        if (deployment.Status != (int)TenantDeploymentStatus.Active) throw Failure(409,"release_deployment_not_active");
        var root = Path.Combine(Options.StateDirectory,target.ToString("N")); PrivateDirectory(root);
        var intent = ReadPrivateJson<ArtimationInfrastructureIntent>(Path.Combine(root,id.ToString("N")+".json"));
        if (type == ArtimationRunnerTypes.Web ? !intent.Browser : !intent.PowerShell) throw Failure(409,"release_capability_not_deployed");
        var slots = DeploymentRunnerSlots(intent,Options).Where(slot => slot.RunnerType == type).ToArray();
        if (slots.Length == 0) throw Failure(409,"release_capability_not_deployed");
        var contexts = new List<ReleaseContext>(slots.Length);
        foreach (var slot in slots) contexts.Add(await ReadReleaseContextAsync(target,id,root,slot,ct));
        return contexts;
    }
    private async Task<ReleaseContext> ReadReleaseContextAsync(Guid target, Guid id, string root, ArtimationInfrastructureRunnerSlot slot, CancellationToken ct)
    {
        var type=slot.RunnerType;
        var directory = Path.Combine(root,slot.DirectoryName); PrivateDirectory(directory);
        var old = ReadPrivateJson<ArtimationRunnerDeploymentOptions>(Path.Combine(directory,"runner.json"));
        var journalPath = Path.Combine(directory,"release-update.json");
        var journal = File.Exists(journalPath) ? ReadPrivateJson<ReleaseJournal>(journalPath) : null;
        if (journal is not null && (journal.TargetOrganizationId != target || journal.DeploymentId != id || journal.RunnerType != type)) throw Failure(409,"release_journal_invalid");
        var bundle = Path.Combine(Options.ReleaseBundleDirectory,type); RequireOrdinaryReleasePath(bundle);
        var entry = Path.Combine(bundle,$"Arty.Artimation.{type}Runner.dll");
        if (!File.Exists(entry) || !File.Exists(Path.Combine(bundle,$"Arty.Artimation.{type}Runner.exe")) ||
            type == ArtimationRunnerTypes.Web && !File.Exists(Path.Combine(bundle,"playwright.ps1"))) throw Failure(409,"release_package_unavailable");
        var manifest = new ReleaseReceipt(bundle,await ReleaseManifestAsync(bundle,ct));
        var hash = Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(entry,ct)));
        var version = FileVersionInfo.GetVersionInfo(entry).ProductVersion ?? throw Failure(409,"release_invalid");
        var next = old with {
            Host = old.Host with { ApplicationVersion=version,BuildSha256=hash,
                AllowInteractiveMicrosoftAuthentication=type==ArtimationRunnerTypes.Web && Environment.UserInteractive },
            Polling = DeploymentPolling(old.Polling.StateDirectory)
        };
        if (journal is not null)
        {
            old = journal.Previous; next = journal.Next;
            if (journal.NextRelease != manifest) throw Failure(409,"release_package_changed");
            var actual = ReadPrivateJson<ArtimationRunnerDeploymentOptions>(Path.Combine(directory,"runner.json"));
            if (!Equivalent(actual,old) && !Equivalent(actual,next)) throw Failure(409,"release_configuration_changed");
        }
        var identity=ReadPrivateJson<IdentityResult>(Path.Combine(directory,"identity.json"));
        if (identity.TargetOrganizationId!=target || identity.RunnerType!=type || (identity.RunnerSlot??1)!=slot.Slot || identity.RunnerInstanceId!=old.Host.RunnerInstanceId ||
            identity.RunnerApplicationId!=old.Certificate.ClientId || identity.DirectoryTenantId!=old.Certificate.TenantId ||
            identity.CertificateThumbprint!=old.Certificate.CertificateThumbprint || identity.CertificateSha256!=old.Certificate.CertificateSha256 ||
            old.Certificate.StoreLocation!="CurrentUser" || old.Certificate.AuthorityHost!="login.microsoftonline.com" ||
            old.Certificate.ApiResourceId!="api://"+identity.ResourceApplicationId.ToString("D")) throw Failure(409,"release_identity_changed");
        ValidateReleaseConfigurations(old,next,target,type);
        if (Path.GetFullPath(old.Polling.StateDirectory) != Path.GetFullPath(Path.Combine(directory,"runner-state")) || old.Host.ApiBaseUri != Options.ApiBaseUri) throw Failure(409,"release_authority_changed");
        var runner = await control.ArtimationRunnerRegistrations.AsNoTracking().SingleOrDefaultAsync(value =>
            value.RunnerInstanceId == old.Host.RunnerInstanceId,ct) ?? throw Failure(409,"registration_unavailable");
        if (!MatchesRelease(runner,old.Host) && (journal is null || !MatchesRelease(runner,next.Host))) throw Failure(409,"release_registration_changed");
        if (!runner.IsEnabled || runner.ScopeType!="Organization" || runner.ScopeOrganizationId!=target || runner.ProtocolVersion!=ArtimationProtocol.CurrentVersion) throw Failure(403,"release_authority_unavailable");
        var fingerprint = Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { target,id,type,
            Previous=ArtimationRunnerSelectorRules.ConfigurationFingerprint(old.Host,old.Certificate),
            Next=ArtimationRunnerSelectorRules.ConfigurationFingerprint(next.Host,next.Certificate),
            PreviousPolling=old.Polling,NextPolling=next.Polling,manifest },Json)));
        if (journal is not null && journal.ReviewFingerprint != fingerprint) throw Failure(409,"release_journal_invalid");
        return new(slot,directory,old,next,manifest,runner,fingerprint,journal);
    }
    private static string FleetReviewFingerprint(IReadOnlyList<ReleaseContext> contexts) =>
        Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(contexts
            .OrderBy(context => context.Slot.Slot)
            .Select(context => new {context.Slot.RunnerType,context.Slot.Slot,context.Slot.DirectoryName,context.Fingerprint}),Json)));
    internal static void ValidateReleaseConfigurations(ArtimationRunnerDeploymentOptions previous,
        ArtimationRunnerDeploymentOptions next, Guid target, string type)
    {
        ArtimationRunnerAtomicSelectorStore.RequireReleaseAuthority(previous.Host,next.Host,previous.Certificate);
        previous.Polling.Validate(); next.Polling.Validate();
        var expectedPolling=DeploymentPolling(previous.Polling.StateDirectory);
        if (previous.Host.RunnerType != type || !previous.Host.TargetOrganizationIds.SequenceEqual(new[]{target}) ||
            previous.Certificate != next.Certificate ||
            !Path.GetFullPath(previous.Polling.StateDirectory).Equals(Path.GetFullPath(next.Polling.StateDirectory),StringComparison.OrdinalIgnoreCase) ||
            next.Polling != expectedPolling)
            throw Failure(409,"release_authority_changed");
    }
    private async Task<ArtimationRunnerRegistration> LockReleaseAuthorityAsync(Guid target, ReleaseContext context, CancellationToken ct)
    {
        var organization = control.Database.IsRelational() ? await control.Organizations.FromSqlInterpolated(
            $"SELECT * FROM organizations WHERE \"Id\"={target} FOR SHARE").AsNoTracking().SingleOrDefaultAsync(ct) : await control.Organizations.AsNoTracking().SingleOrDefaultAsync(value=>value.Id==target,ct);
        if (organization?.IsActive != true) throw Failure(403,"release_authority_unavailable");
        var runner = await ArtimationRunnerIdleReleaseFence.RequireAsync(control,context.Runner.RunnerInstanceId,ct);
        var bindings = await control.ArtimationRunnerWorkloadBindings.AsNoTracking().Where(value=>value.RunnerRegistrationId==runner.Id && value.IsEnabled).Take(2).ToArrayAsync(ct);
        if (bindings.Length != 1) throw Failure(403,"release_authority_unavailable");
        var binding = control.Database.IsRelational() ? await control.ArtimationRunnerWorkloadBindings.FromSqlInterpolated(
            $"SELECT * FROM artimation_runner_workload_bindings WHERE \"Id\"={bindings[0].Id} FOR SHARE").AsNoTracking().SingleAsync(ct) : bindings[0];
        var provider = control.Database.IsRelational() ? await control.OrganizationIdentityProviders.FromSqlInterpolated(
            $"SELECT * FROM organization_identity_providers WHERE \"Id\"={binding.OrganizationIdentityProviderId} FOR SHARE").AsNoTracking().SingleOrDefaultAsync(ct) : await control.OrganizationIdentityProviders.AsNoTracking().SingleOrDefaultAsync(value=>value.Id==binding.OrganizationIdentityProviderId,ct);
        var auth = configuration.GetSection(ArtimationRunnerAuthenticationOptions.SectionName).Get<ArtimationRunnerAuthenticationOptions>();
        var certificate = context.Previous.Certificate;
        var identity=ReadPrivateJson<IdentityResult>(Path.Combine(context.Directory,"identity.json"));
        if (!runner.IsEnabled || runner.ScopeType!="Organization" || runner.ScopeOrganizationId!=target || runner.ProtocolVersion!=ArtimationProtocol.CurrentVersion ||
            !MatchesRelease(runner,context.Previous.Host) && (context.Journal is null || !MatchesRelease(runner,context.Next.Host)) ||
            !binding.IsEnabled || binding.DisabledAtUtc.HasValue || binding.ServicePrincipalObjectId!=identity.RunnerServicePrincipalId ||
            provider?.IsEnabled != true || provider.ProviderType!=IdentityProviderType.MicrosoftEntra || provider.OrganizationId!=target ||
            provider.ExternalTenantId != certificate.TenantId.ToString("D") || provider.Issuer != $"https://login.microsoftonline.com/{certificate.TenantId:D}/v2.0" ||
            auth?.Enabled != true || !auth.IsValid() || auth.AuthorityProfileKey != binding.AuthorityProfileKey || !auth.AllowsIssuer(binding.Issuer,binding.TenantId) ||
            binding.ApplicationId!=certificate.ClientId || binding.TenantId!=certificate.TenantId || binding.Issuer!=provider.Issuer ||
            certificate.ApiResourceId!="api://"+auth.Audience) throw Failure(403,"release_authority_unavailable");
        return runner;
    }
    private async Task<ArtimationRunnerAtomicSelectorStore> OpenReleaseSelectorsAsync(ReleaseContext context, CancellationToken ct)
    {
        var path=Path.Combine(context.Previous.Polling.StateDirectory,"selectors.json");
        if (!File.Exists(path)) throw Failure(409,"release_selectors_unavailable");
        var state=ReadPrivateJson<ArtimationRunnerSelectorSnapshot>(path);
        var host=state.ConfigurationFingerprint==ArtimationRunnerSelectorRules.ConfigurationFingerprint(context.Previous.Host,context.Previous.Certificate)
            ? context.Previous.Host : context.Journal is not null && state.ConfigurationFingerprint==ArtimationRunnerSelectorRules.ConfigurationFingerprint(context.Next.Host,context.Next.Certificate)
                ? context.Next.Host : throw Failure(409,"release_selector_changed");
        return await ArtimationRunnerAtomicSelectorStore.OpenAsync(context.Previous.Polling,host,context.Previous.Certificate,ct);
    }
    private async Task CompleteReleaseFilesAsync(ReleaseContext context, ArtimationRunnerAtomicSelectorStore selectors,
        ArtimationRunnerDeploymentOptions desired, ReleaseReceipt? receipt, EnrollmentReceipt? enrollment, CancellationToken ct)
    {
        var original=selectors.Snapshot.ConfigurationFingerprint==ArtimationRunnerSelectorRules.ConfigurationFingerprint(context.Previous.Host,context.Previous.Certificate)
            ? context.Previous.Host : context.Next.Host;
        await selectors.RebindIdleReleaseAsync(original,desired.Host,desired.Certificate,ct);
        AtomicWrite(Path.Combine(context.Directory,"runner.json"),JsonSerializer.Serialize(desired,Json));
        // Recovery of the prior release never deletes an existing receipt; null is an explicit initial-package marker.
        AtomicWrite(Path.Combine(context.Directory,"release.json"),JsonSerializer.Serialize(receipt,Json));
        if (enrollment is not null) AtomicWrite(Path.Combine(context.Directory,"enrollment.json"),JsonSerializer.Serialize(
            enrollment,Json));
    }
    private void VerifyInstalledReleases(string root,ArtimationInfrastructureIntent intent)
    {
        foreach(var runner in DeploymentRunnerSlots(intent,Options)) {
            var directory=Path.Combine(root,runner.DirectoryName);var release=ReadInstalledRelease(directory);
            if(release is not null)AtomicWrite(Path.Combine(directory,"release.json"),JsonSerializer.Serialize(release with{Verified=true},Json));
        }
    }
    private bool InstalledReleaseNeedsVerification(Guid target)
    {
        var root=Path.Combine(Options.StateDirectory,target.ToString("N"));
        if(!Directory.Exists(root))return false;
        return Directory.EnumerateDirectories(root).Select(Path.GetFileName).Where(name=>name is not null &&
                (name=="Web"||name=="Windows"||System.Text.RegularExpressions.Regex.IsMatch(name,"^(Web|Windows)-([2-9]|10)$",System.Text.RegularExpressions.RegexOptions.CultureInvariant)))
            .Any(name=>ReadInstalledRelease(Path.Combine(root,name!)) is {Verified:false});
    }
    private string ResolveInstalledBundle(string directory, string type)
    {
        if (File.Exists(Path.Combine(directory,"release-update.json"))) throw Failure(409,"release_recovery_required");
        var release=ReadInstalledRelease(directory);
        if (release is null)
        {
            var candidate=Path.Combine(Options.ReleaseBundleDirectory,type);
            return Path.IsPathFullyQualified(Options.ReleaseBundleDirectory) && Directory.Exists(candidate)
                ? candidate
                : Path.Combine(Options.BundleDirectory,type);
        }
        if (!IsApprovedInstalledBundle(Options,release.BundleDirectory,type) ||
            ReleaseManifestAsync(release.BundleDirectory,default).GetAwaiter().GetResult()!=release.ManifestFingerprint) throw Failure(409,"release_package_changed");
        return release.BundleDirectory;
    }
    internal static bool IsApprovedInstalledBundle(ArtimationInfrastructureOptions options, string directory, string type)
    {
        if (type is not ("Web" or "Windows") || !Path.IsPathFullyQualified(directory)) return false;
        return new[] { options.ReleaseBundleDirectory }.Concat(options.RetainedReleaseBundleDirectories)
            .Where(Path.IsPathFullyQualified).Any(root => directory == Path.Combine(root,type));
    }
    private static ReleaseReceipt? ReadInstalledRelease(string directory)
    {
        var path=Path.Combine(directory,"release.json");
        return File.Exists(path) ? JsonSerializer.Deserialize<ReleaseReceipt?>(ReadPrivateText(path),Json) : null;
    }
    private static bool Equivalent(ArtimationRunnerDeploymentOptions left, ArtimationRunnerDeploymentOptions right)=>JsonSerializer.Serialize(left,Json)==JsonSerializer.Serialize(right,Json);
    internal static bool DetermineCommittedRelease(ArtimationRunnerRegistration runner,
        ArtimationRunnerHostOptions previous,ArtimationRunnerHostOptions next)
    {
        if(previous.BuildSha256==next.BuildSha256)throw Failure(409,"release_journal_invalid");
        if(MatchesRelease(runner,next))return true;
        if(MatchesRelease(runner,previous))return false;
        throw Failure(409,"release_registration_changed");
    }
    private static bool MatchesRelease(ArtimationRunnerRegistration runner,ArtimationRunnerHostOptions host)=>runner.RunnerInstanceId==host.RunnerInstanceId && runner.RunnerType==host.RunnerType && runner.ApplicationVersion==host.ApplicationVersion && runner.BuildSha256==host.BuildSha256;
    internal static T ReadPrivateJson<T>(string path)
    {
        var text=ReadPrivateText(path);
        using var document=JsonDocument.Parse(text,new JsonDocumentOptions{MaxDepth=32});
        RequireUniqueReleaseFields(document.RootElement);
        return JsonSerializer.Deserialize<T>(text,Json)??throw Failure(409,"release_file_invalid");
    }
    private static void RequireUniqueReleaseFields(JsonElement node)
    {
        if(node.ValueKind==JsonValueKind.Object) {
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var property in node.EnumerateObject()) {
                if(!names.Add(property.Name))throw Failure(409,"release_file_invalid");
                RequireUniqueReleaseFields(property.Value);
            }
        }else if(node.ValueKind==JsonValueKind.Array)foreach(var value in node.EnumerateArray())RequireUniqueReleaseFields(value);
    }
    private static string ReadPrivateText(string path)
    {
        RequireOrdinaryReleasePath(path);
        if (!File.Exists(path) || new FileInfo(path).Length>65536) throw Failure(409,"release_file_invalid");
        return File.ReadAllText(path);
    }
    private static void RequireOrdinaryReleasePath(string path)
    {
        if (!Path.IsPathFullyQualified(path)) throw Failure(409,"release_file_invalid");
        for (FileSystemInfo? node=Directory.Exists(path)?new DirectoryInfo(path):new FileInfo(path);node is not null;
            node=node is DirectoryInfo directory?directory.Parent:((FileInfo)node).Directory)
            if (node.LinkTarget is not null || node.Exists && (node.Attributes&FileAttributes.ReparsePoint)!=0) throw Failure(409,"release_file_invalid");
    }
    internal static async Task<string> ReleaseManifestAsync(string directory,CancellationToken ct)
    {
        RequireOrdinaryReleasePath(directory);
        var entries=new List<object>();
        foreach(var file in Directory.EnumerateFiles(directory,"*",SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            RequireOrdinaryReleasePath(file); await using var input=File.OpenRead(file);
            entries.Add(new {Name=Path.GetRelativePath(directory,file),Hash=Convert.ToHexStringLower(await SHA256.HashDataAsync(input,ct))});
        }
        return Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(entries,Json)));
    }
    private static void ArchiveReleaseJournal(string directory,ReleaseJournal journal)
    {
        var archive=Path.Combine(directory,"release-"+journal.RegistrationToken.ToString("N")+".json");
        AtomicWrite(archive,JsonSerializer.Serialize(journal,Json));
        // Keep the original receipt as evidence; mark completion by renaming, never discard state.
        File.Move(Path.Combine(directory,"release-update.json"),archive+".settled",false);
    }
}
