using Arty.Application.Frameworks;

namespace Arty.Api.Tests.Frameworks;

public sealed class CmmcObjectiveRollupRulesTests
{
    [Fact]
    public void Cmmc_AllNotApplicableObjectives_RollRequirementToMet()
    {
        var generic =
            FrameworkRules.RollUpDetermination(
                new[]
                {
                    FrameworkDeterminations.NotApplicable,
                    FrameworkDeterminations.NotApplicable
                });

        Assert.Equal(
            FrameworkDeterminations.NotApplicable,
            generic);

        var result =
            FrameworkRules.NormalizeRolledUpDetermination(
                generic,
                notApplicableEquivalentToMet: true);

        Assert.Equal(
            FrameworkDeterminations.Met,
            result);
    }

    [Fact]
    public void CustomFramework_AllNotApplicable_RemainsNotApplicable()
    {
        var generic =
            FrameworkRules.RollUpDetermination(
                new[]
                {
                    FrameworkDeterminations.NotApplicable,
                    FrameworkDeterminations.NotApplicable
                });

        var result =
            FrameworkRules.NormalizeRolledUpDetermination(
                generic,
                notApplicableEquivalentToMet: false);

        Assert.Equal(
            FrameworkDeterminations.NotApplicable,
            result);
    }

    [Fact]
    public void Cmmc_MetAndNotApplicable_RollsRequirementToMet()
    {
        var generic =
            FrameworkRules.RollUpDetermination(
                new[]
                {
                    FrameworkDeterminations.Met,
                    FrameworkDeterminations.NotApplicable
                });

        var result =
            FrameworkRules.NormalizeRolledUpDetermination(
                generic,
                notApplicableEquivalentToMet: true);

        Assert.Equal(
            FrameworkDeterminations.Met,
            result);
    }

    [Fact]
    public void Cmmc_AnyNotMetObjective_RollsRequirementToNotMet()
    {
        var generic =
            FrameworkRules.RollUpDetermination(
                new[]
                {
                    FrameworkDeterminations.Met,
                    FrameworkDeterminations.NotApplicable,
                    FrameworkDeterminations.NotMet
                });

        var result =
            FrameworkRules.NormalizeRolledUpDetermination(
                generic,
                notApplicableEquivalentToMet: true);

        Assert.Equal(
            FrameworkDeterminations.NotMet,
            result);
    }

    [Fact]
    public void Cmmc_UnresolvedObjective_PreventsRequirementFromBecomingMet()
    {
        var generic =
            FrameworkRules.RollUpDetermination(
                new[]
                {
                    FrameworkDeterminations.Met,
                    FrameworkDeterminations.NeedsEvidence,
                    FrameworkDeterminations.NotApplicable
                });

        var result =
            FrameworkRules.NormalizeRolledUpDetermination(
                generic,
                notApplicableEquivalentToMet: true);

        Assert.Equal(
            FrameworkDeterminations.NeedsEvidence,
            result);
    }
}