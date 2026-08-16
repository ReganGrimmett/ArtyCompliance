using Arty.Api.Data.Tenant.Frameworks;

namespace Arty.Api.Tests.Frameworks;

public sealed class BuiltInCmmcFrameworkCatalogTests
{
    [Fact]
    public void Catalog_ContainsObjectiveCompleteVersionedBaselines()
    {
        var catalog =
            BuiltInCmmcFrameworkCatalog
                .Current;

        Assert.Equal(
            2,
            catalog.SchemaVersion);

        Assert.Equal(
            BuiltInCmmcFrameworkCatalog.PolicyProfile,
            catalog.PolicyProfile);

        Assert.Equal(
            11,
            catalog.Sources.Count);

        Assert.Equal(
            2,
            catalog.Sources.Count(
                x =>
                    x.Role ==
                    "StructuredAssessmentProcedureSource"));

        Assert.Equal(
            3,
            catalog.Frameworks.Count);

        Assert.All(
            catalog.Frameworks,
            framework =>
            {
                Assert.Equal(
                    BuiltInCmmcFrameworkCatalog
                        .ObjectiveBaselineReleaseKey,
                    framework.ReleaseKey);

                Assert.Equal(
                    BuiltInCmmcFrameworkCatalog
                        .ObjectiveBaselineVersionLabel,
                    framework.VersionLabel);

                Assert.All(
                    framework.Requirements,
                    requirement =>
                        Assert.NotEmpty(
                            requirement.Objectives));
            });
    }

    [Fact]
    public void Catalog_HasExpectedRequirementObjectiveAndScoringCounts()
    {
        var catalog =
            BuiltInCmmcFrameworkCatalog
                .Current;

        var level1 =
            Assert.Single(
                catalog.Frameworks,
                x =>
                    x.Code ==
                    "CMMC-L1");

        Assert.Equal(
            15,
            level1.Requirements.Count);

        Assert.Equal(
            0,
            level1.Requirements.Count(
                x => x.ScoreBearing));

        Assert.Equal(
            59,
            level1.Requirements
                .SelectMany(
                    x => x.Objectives)
                .Count());

        var level2 =
            Assert.Single(
                catalog.Frameworks,
                x =>
                    x.Code ==
                    "CMMC-L2-R2");

        Assert.Equal(
            110,
            level2.Requirements.Count);

        Assert.Equal(
            110,
            level2.Requirements.Count(
                x => x.ScoreBearing));

        Assert.Equal(
            320,
            level2.Requirements
                .SelectMany(
                    x => x.Objectives)
                .Count());

        var level3 =
            Assert.Single(
                catalog.Frameworks,
                x =>
                    x.Code ==
                    "CMMC-L3-R2");

        Assert.Equal(
            134,
            level3.Requirements.Count);

        Assert.Equal(
            24,
            level3.Requirements.Count(
                x => x.ScoreBearing));

        Assert.Equal(
            421,
            level3.Requirements
                .SelectMany(
                    x => x.Objectives)
                .Count());

        Assert.Equal(
            22,
            level3.Requirements
                .SelectMany(
                    x => x.Objectives)
                .Count(
                    x =>
                        x.ObjectiveType ==
                        "ODP"));
    }

    [Fact]
    public void Catalog_ObjectiveLogicalKeysAndCodesAreUniquePerFramework()
    {
        var catalog =
            BuiltInCmmcFrameworkCatalog
                .Current;

        foreach (var framework in catalog.Frameworks)
        {
            var objectives =
                framework.Requirements
                    .SelectMany(
                        x => x.Objectives)
                    .ToArray();

            Assert.Equal(
                objectives.Length,
                objectives
                    .Select(x => x.LogicalKey)
                    .Distinct(
                        StringComparer.Ordinal)
                    .Count());

            Assert.Equal(
                objectives.Length,
                objectives
                    .Select(x => x.Code)
                    .Distinct(
                        StringComparer.Ordinal)
                    .Count());
        }
    }
}