using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Application.Frameworks;

namespace Arty.Api.Data.Tenant.Frameworks;

public static class BuiltInCmmcFrameworkCatalog
{
    public const string PolicyProfile =
        CmmcPolicyProfiles.Cmmc32Cfr170V1;

    public const string ResourceName =
        "Arty.Cmmc.Baselines.json";

    public const string ObjectiveBaselineReleaseKey =
        "ARTY-CMMC-2026.08-OBJECTIVES-V1";

    public const string ObjectiveBaselineVersionLabel =
        "32 CFR Part 170 - Arty Objective Baseline 2026.08";

    private static readonly Lazy<CmmcBaselineCatalog>
        Catalog =
            new(
                Load,
                LazyThreadSafetyMode.ExecutionAndPublication);

    public static CmmcBaselineCatalog Current =>
        Catalog.Value;

    public static Guid SystemUserId =>
        DeterministicGuid(
            "system-user");

    public static Guid DeterministicGuid(
        string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            key);

        var source =
            Encoding.UTF8.GetBytes(
                $"arty:cmmc:v1:{key}");

        var hash =
            SHA256.HashData(
                source);

        var value =
            hash
                .AsSpan(
                    0,
                    16)
                .ToArray();

        value[6] =
            (byte)(
                (value[6] & 0x0f) |
                0x50);

        value[8] =
            (byte)(
                (value[8] & 0x3f) |
                0x80);

        return new Guid(
            value);
    }

    private static CmmcBaselineCatalog Load()
    {
        using var stream =
            typeof(
                BuiltInCmmcFrameworkCatalog)
                .Assembly
                .GetManifestResourceStream(
                    ResourceName)
            ?? throw new InvalidOperationException(
                $"Embedded CMMC baseline resource '{ResourceName}' was not found.");

        var catalog =
            JsonSerializer.Deserialize<
                CmmcBaselineCatalog>(
                stream,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive =
                        true
                })
            ?? throw new InvalidOperationException(
                "The embedded CMMC baseline catalog could not be deserialized.");

        Validate(
            catalog);

        return catalog;
    }

    private static void Validate(
        CmmcBaselineCatalog catalog)
    {
        if (catalog.SchemaVersion != 2)
        {
            throw new InvalidOperationException(
                $"Unsupported CMMC catalog schema version '{catalog.SchemaVersion}'.");
        }

        if (!string.Equals(
                catalog.PolicyProfile,
                PolicyProfile,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The CMMC catalog policy profile does not match the Arty policy profile.");
        }

        if (!Regex.IsMatch(
                catalog.CatalogFingerprint ??
                    string.Empty,
                "^[a-f0-9]{64}$",
                RegexOptions.CultureInvariant))
        {
            throw new InvalidOperationException(
                "The CMMC catalog fingerprint is missing or invalid.");
        }

        ValidateSources(
            catalog);

        if (catalog.Frameworks.Count != 3)
        {
            throw new InvalidOperationException(
                "Exactly three built-in CMMC frameworks are required.");
        }

        ValidateFramework(
            catalog,
            code: "CMMC-L1",
            requirementCount: 15,
            familyCount: 6,
            scoreBearingCount: 0,
            objectiveCount: 59);

        ValidateFramework(
            catalog,
            code: "CMMC-L2-R2",
            requirementCount: 110,
            familyCount: 14,
            scoreBearingCount: 110,
            objectiveCount: 320);

        ValidateFramework(
            catalog,
            code: "CMMC-L3-R2",
            requirementCount: 134,
            familyCount: 14,
            scoreBearingCount: 24,
            objectiveCount: 421);

        var level3 =
            catalog.Frameworks.Single(
                x =>
                    x.Code ==
                    "CMMC-L3-R2");

        var odpCount =
            level3.Requirements
                .SelectMany(
                    x => x.Objectives)
                .Count(
                    x =>
                        x.ObjectiveType ==
                        "ODP");

        if (odpCount != 22)
        {
            throw new InvalidOperationException(
                $"CMMC Level 3 contains {odpCount} ODP nodes; expected 22.");
        }
    }

    private static void ValidateSources(
        CmmcBaselineCatalog catalog)
    {
        var expected =
            new Dictionary<string, string>(
                StringComparer.Ordinal)
            {
                ["32 CFR 170.14 CMMC model"] =
                    "NormativeRegulatorySource",

                ["32 CFR 170.15 Level 1 mapping"] =
                    "NormativeRegulatoryMapping",

                ["32 CFR 170.24 CMMC scoring"] =
                    "NormativeRegulatorySource",

                ["48 CFR 52.204-21"] =
                    "NormativeRequirementSource",

                ["NIST SP 800-171 Rev. 2 normative PDF"] =
                    "NormativeRequirementSource",

                ["NIST SP 800-171 Rev. 2 requirements CSV"] =
                    "StructuredImportSource",

                ["NIST SP 800-171A June 2018 normative PDF"] =
                    "NormativeAssessmentProcedureSource",

                ["NIST SP 800-172 February 2021 normative PDF"] =
                    "NormativeEnhancedRequirementSource",

                ["NIST SP 800-172A March 2022 normative PDF"] =
                    "NormativeAssessmentProcedureSource",

                ["NIST SP 800-171A June 2018 assessment procedures CSV"] =
                    "StructuredAssessmentProcedureSource",

                ["NIST SP 800-172A March 2022 assessment procedures CSV"] =
                    "StructuredAssessmentProcedureSource"
            };

        if (catalog.Sources.Count !=
            expected.Count)
        {
            throw new InvalidOperationException(
                $"The CMMC catalog contains {catalog.Sources.Count} provenance sources; expected {expected.Count}.");
        }

        var duplicateUri =
            catalog.Sources
                .GroupBy(
                    x => x.Uri,
                    StringComparer.Ordinal)
                .FirstOrDefault(
                    x => x.Count() > 1);

        if (duplicateUri is not null)
        {
            throw new InvalidOperationException(
                $"CMMC provenance contains duplicate URI '{duplicateUri.Key}'.");
        }

        foreach (var item in expected)
        {
            var source =
                catalog.Sources
                    .SingleOrDefault(
                        x =>
                            string.Equals(
                                x.Name,
                                item.Key,
                                StringComparison.Ordinal))
                ?? throw new InvalidOperationException(
                    $"Required CMMC provenance source '{item.Key}' is missing.");

            if (!string.Equals(
                    source.Role,
                    item.Value,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"CMMC provenance source '{item.Key}' has invalid role '{source.Role}'.");
            }

            if (!Uri.TryCreate(
                    source.Uri,
                    UriKind.Absolute,
                    out var uri) ||
                !string.Equals(
                    uri.Scheme,
                    Uri.UriSchemeHttps,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"CMMC provenance source '{item.Key}' does not use HTTPS.");
            }

            if (!Regex.IsMatch(
                    source.Sha256 ??
                        string.Empty,
                    "^[a-fA-F0-9]{64}$",
                    RegexOptions.CultureInvariant))
            {
                throw new InvalidOperationException(
                    $"CMMC provenance source '{item.Key}' has an invalid SHA-256 hash.");
            }
        }
    }

    private static void ValidateFramework(
        CmmcBaselineCatalog catalog,
        string code,
        int requirementCount,
        int familyCount,
        int scoreBearingCount,
        int objectiveCount)
    {
        var framework =
            catalog.Frameworks
                .SingleOrDefault(
                    x =>
                        string.Equals(
                            x.Code,
                            code,
                            StringComparison.Ordinal))
            ?? throw new InvalidOperationException(
                $"Required CMMC baseline '{code}' is missing.");

        if (!string.Equals(
                framework.ReleaseKey,
                ObjectiveBaselineReleaseKey,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"CMMC baseline '{code}' has an invalid release key.");
        }

        if (!string.Equals(
                framework.VersionLabel,
                ObjectiveBaselineVersionLabel,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"CMMC baseline '{code}' has an invalid objective-baseline version label.");
        }

        if (framework.Requirements.Count !=
            requirementCount)
        {
            throw new InvalidOperationException(
                $"CMMC baseline '{code}' contains {framework.Requirements.Count} requirements; expected {requirementCount}.");
        }

        var actualFamilyCount =
            framework.Requirements
                .Select(
                    x => x.FamilyCode)
                .Distinct(
                    StringComparer.Ordinal)
                .Count();

        if (actualFamilyCount !=
            familyCount)
        {
            throw new InvalidOperationException(
                $"CMMC baseline '{code}' contains {actualFamilyCount} families/domains; expected {familyCount}.");
        }

        var scoringCount =
            framework.Requirements.Count(
                x => x.ScoreBearing);

        if (scoringCount !=
            scoreBearingCount)
        {
            throw new InvalidOperationException(
                $"CMMC baseline '{code}' contains {scoringCount} score-bearing requirements; expected {scoreBearingCount}.");
        }

        if (!FrameworkRules.IsKnownScoringMethod(
                framework.Scoring.Method))
        {
            throw new InvalidOperationException(
                $"CMMC baseline '{code}' uses unknown scoring method '{framework.Scoring.Method}'.");
        }

        var duplicateRequirement =
            framework.Requirements
                .GroupBy(
                    x => x.Code,
                    StringComparer.Ordinal)
                .FirstOrDefault(
                    x => x.Count() > 1);

        if (duplicateRequirement is not null)
        {
            throw new InvalidOperationException(
                $"CMMC baseline '{code}' contains duplicate requirement '{duplicateRequirement.Key}'.");
        }

        if (framework.Requirements.Any(
                x =>
                    x.Objectives is null ||
                    x.Objectives.Count == 0))
        {
            throw new InvalidOperationException(
                $"CMMC baseline '{code}' contains a requirement without assessment objectives.");
        }

        var objectives =
            framework.Requirements
                .SelectMany(
                    x => x.Objectives)
                .ToArray();

        if (objectives.Length !=
            objectiveCount)
        {
            throw new InvalidOperationException(
                $"CMMC baseline '{code}' contains {objectives.Length} assessment objectives; expected {objectiveCount}.");
        }

        var duplicateLogicalKey =
            objectives
                .GroupBy(
                    x => x.LogicalKey,
                    StringComparer.Ordinal)
                .FirstOrDefault(
                    x => x.Count() > 1);

        if (duplicateLogicalKey is not null)
        {
            throw new InvalidOperationException(
                $"CMMC baseline '{code}' contains duplicate objective logical key '{duplicateLogicalKey.Key}'.");
        }

        var duplicateCode =
            objectives
                .GroupBy(
                    x => x.Code,
                    StringComparer.Ordinal)
                .FirstOrDefault(
                    x => x.Count() > 1);

        if (duplicateCode is not null)
        {
            throw new InvalidOperationException(
                $"CMMC baseline '{code}' contains duplicate objective code '{duplicateCode.Key}'.");
        }

        foreach (var objective in objectives)
        {
            if (
                string.IsNullOrWhiteSpace(
                    objective.LogicalKey) ||
                string.IsNullOrWhiteSpace(
                    objective.Identifier) ||
                string.IsNullOrWhiteSpace(
                    objective.Code) ||
                string.IsNullOrWhiteSpace(
                    objective.Title) ||
                string.IsNullOrWhiteSpace(
                    objective.Description) ||
                string.IsNullOrWhiteSpace(
                    objective.SourceReference) ||
                (
                    objective.ObjectiveType !=
                        "DeterminationStatement" &&
                    objective.ObjectiveType !=
                        "ODP"
                )
            )
            {
                throw new InvalidOperationException(
                    $"CMMC baseline '{code}' contains an invalid assessment objective.");
            }
        }
    }
}

public sealed record CmmcBaselineCatalog(
    int SchemaVersion,
    string PolicyProfile,
    string SnapshotDate,
    string CatalogFingerprint,
    List<CmmcBaselineSource> Sources,
    List<CmmcBaselineFramework> Frameworks);

public sealed record CmmcBaselineSource(
    string Name,
    string Role,
    string Uri,
    string Sha256);

public sealed record CmmcBaselineFramework(
    string Key,
    string Code,
    string Name,
    string Description,
    string Level,
    string Profile,
    string ReleaseKey,
    string VersionLabel,
    string Revision,
    CmmcBaselineScoring Scoring,
    List<CmmcBaselineRequirement> Requirements);

public sealed record CmmcBaselineScoring(
    string Name,
    string Method,
    string? PresetKey,
    decimal InitialScore,
    bool AllowNegativeScores,
    decimal? MinimumScore,
    decimal? MaximumScore);

public sealed record CmmcBaselineRequirement(
    string LogicalKey,
    string Code,
    string FamilyCode,
    string FamilyName,
    string Title,
    string Description,
    string? Guidance,
    string SourceKind,
    string SourceReference,
    bool ScoreBearing,
    int NotMetDeduction,
    string? SpecialScoring,
    List<CmmcBaselineObjective> Objectives);

public sealed record CmmcBaselineObjective(
    string LogicalKey,
    string Identifier,
    string Code,
    string Title,
    string Description,
    string SourceReference,
    string ObjectiveType);