using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsServiceAccountNamingConventionDetectionTests
{
    private static readonly ComplianceServiceAccountNamingConventionPattern[] Rules =
    [
        new()
        {
            Mode = "Include",
            Pattern = "^[a-z]+\\.[a-z][a-z'-]*$"
        }
    ];

    [Theory]
    [InlineData("john.smith@contoso.test", false)]
    [InlineData("j.smith@contoso.test", false)]
    [InlineData("JOHN.SMITH@contoso.test", false)]
    [InlineData("john_smith@contoso.test", true)]
    [InlineData("jsmith@contoso.test", true)]
    [InlineData(null, false)]
    public void Deviation_evaluates_only_the_upn_local_part(
        string? upn,
        bool expected)
    {
        Assert.Equal(
            expected,
            ComplianceServiceAccountNamingConventionRules.IsDeviation(
                upn,
                Rules));
    }

    [Fact]
    public void Enabled_signal_requires_an_approved_pattern()
    {
        var configuration = RulesConfiguration(
            namingPatterns: []);

        var exception =
            Assert.Throws<ComplianceOperationsSettingsValidationException>(
                () => ComplianceOperationsSettingsSchema.Normalize(
                    ComplianceOperationsSettingsSectionKeys.ServiceAccountRules,
                    JsonSerializer.SerializeToElement(
                        configuration,
                        ComplianceOperationsSettingsDefaults.JsonOptions)));

        Assert.EndsWith(
            "pattern_required",
            exception.Code);
    }

    [Fact]
    public void Pattern_level_exclude_is_rejected_in_favor_of_governed_exclusions()
    {
        var configuration = RulesConfiguration(
            namingPatterns:
            [
                new()
                {
                    Mode = "Exclude",
                    Pattern = "^breakglass[0-9]+$"
                }
            ]);

        var exception =
            Assert.Throws<ComplianceOperationsSettingsValidationException>(
                () => ComplianceOperationsSettingsSchema.Normalize(
                    ComplianceOperationsSettingsSectionKeys.ServiceAccountRules,
                    JsonSerializer.SerializeToElement(
                        configuration,
                        ComplianceOperationsSettingsDefaults.JsonOptions)));

        Assert.EndsWith(
            "mode_invalid",
            exception.Code);

        Assert.Contains(
            "Governed Exclusions",
            exception.Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Normalization_trims_and_preserves_only_the_approved_pattern()
    {
        var configuration = RulesConfiguration(
            namingPatterns:
            [
                new()
                {
                    Mode = "Include",
                    Pattern = " ^[a-z]+\\.[a-z][a-z'-]*$ "
                }
            ]);

        var normalized =
            ComplianceOperationsSettingsSchema.Normalize(
                ComplianceOperationsSettingsSectionKeys.ServiceAccountRules,
                JsonSerializer.SerializeToElement(
                    configuration,
                    ComplianceOperationsSettingsDefaults.JsonOptions));

        var value =
            JsonSerializer.Deserialize<ComplianceServiceAccountRulesConfiguration>(
                normalized.ConfigurationJson,
                ComplianceOperationsSettingsDefaults.JsonOptions)!;

        var pattern =
            Assert.Single(
                value.NamingConventionPatterns);

        Assert.Equal(
            "Include",
            pattern.Mode);

        Assert.Equal(
            "^[a-z]+\\.[a-z][a-z'-]*$",
            pattern.Pattern);
    }

    [Fact]
    public async Task Detection_adds_deviation_signal_for_nonstandard_upn()
    {
        await using var db = CreateDb();
        var target = Guid.NewGuid();
        var user =
            AddUser(
                db,
                target,
                "John Smith",
                "john_smith@contoso.test");

        await db.SaveChangesAsync();

        var service =
            new ComplianceOperationsServiceAccountDetectionService();

        await service.EvaluateUserAsync(
            db,
            target,
            user.Id,
            RulesConfiguration(),
            suppliedSignals: [],
            replacingUserBindingId: null,
            evaluatedAtUtc: DateTime.UtcNow);

        await db.SaveChangesAsync();

        var profile =
            Assert.Single(
                await db
                    .Set<ComplianceServiceAccountProfile>()
                    .ToArrayAsync());

        var signals =
            JsonSerializer.Deserialize<string[]>(
                profile.CandidateSignalsJson)!;

        Assert.Contains(
            ComplianceServiceAccountNamingConventionRules.SignalKey,
            signals);
    }

    [Fact]
    public async Task Governed_exclusion_suppresses_nonstandard_account_candidate()
    {
        await using var db = CreateDb();
        var target = Guid.NewGuid();
        var user =
            AddUser(
                db,
                target,
                "Break Glass 01",
                "breakglass01@contoso.test");

        await db.SaveChangesAsync();

        var rules =
            RulesConfiguration(
                excludedCanonicalUserIds:
                [
                    user.Id
                ]);

        var service =
            new ComplianceOperationsServiceAccountDetectionService();

        await service.EvaluateUserAsync(
            db,
            target,
            user.Id,
            rules,
            suppliedSignals: [],
            replacingUserBindingId: null,
            evaluatedAtUtc: DateTime.UtcNow);

        await db.SaveChangesAsync();

        Assert.Empty(
            await db
                .Set<ComplianceServiceAccountProfile>()
                .ToArrayAsync());
    }

    private static ComplianceServiceAccountRulesConfiguration RulesConfiguration(
        IReadOnlyCollection<ComplianceServiceAccountNamingConventionPattern>? namingPatterns = null,
        IReadOnlyCollection<Guid>? excludedCanonicalUserIds = null) =>
        new()
        {
            EnabledSignalKeys =
            [
                ComplianceServiceAccountNamingConventionRules.SignalKey
            ],
            NamePatterns = ["^svc"],
            NamingConventionPatterns =
                namingPatterns?.ToList() ?? Rules.ToList(),
            CandidateThreshold = 1,
            ExcludedCanonicalUserIds =
                excludedCanonicalUserIds?.ToList() ?? [],
            AllowedReviewCadenceKeys = [],
            DefaultReviewCadenceKey = null
        };

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    $"step240obr33cr2b2lr1r5-{Guid.NewGuid():N}")
                .Options;

        return new TenantDbContext(options);
    }

    private static ComplianceUser AddUser(
        TenantDbContext db,
        Guid target,
        string displayName,
        string? upn)
    {
        var user =
            new ComplianceUser
            {
                TargetOrganizationId = target,
                DisplayName = displayName,
                UserPrincipalName = upn,
                UserType = "Member",
                Status = "Enabled",
                AggregateFingerprint = new string('a', 64),
                Version = 1,
                ConcurrencyToken = Guid.NewGuid(),
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            };

        db.Set<ComplianceUser>()
            .Add(user);

        return user;
    }
}
