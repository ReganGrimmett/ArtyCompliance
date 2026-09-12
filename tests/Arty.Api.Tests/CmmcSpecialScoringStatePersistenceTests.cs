using System.ComponentModel.DataAnnotations;
using Arty.Api.Data.Tenant.Execution;

namespace Arty.Api.Tests.Frameworks;

public sealed class CmmcSpecialScoringStatePersistenceTests
{
    [Fact]
    public void Execution_state_exposes_bounded_special_scoring_state()
    {
        var property =
            typeof(AssessmentExecutionNodeState)
                .GetProperty(
                    "SpecialScoringState");

        Assert.NotNull(property);
        Assert.Equal(
            typeof(string),
            property!.PropertyType);

        var maxLength =
            property.GetCustomAttributes(
                    typeof(MaxLengthAttribute),
                    inherit: true)
                .Cast<MaxLengthAttribute>()
                .Single();

        Assert.Equal(
            100,
            maxLength.Length);
    }

    [Fact]
    public void Execution_read_model_surfaces_special_scoring_state()
    {
        var property =
            typeof(AssessmentExecutionNodeResult)
                .GetProperty(
                    "SpecialScoringState");

        Assert.NotNull(property);
        Assert.Equal(
            typeof(string),
            property!.PropertyType);
    }

    [Fact]
    public void Canonical_cmmc_special_states_fit_persistence_boundary()
    {
        var values =
            new[]
            {
                Arty.Application.Frameworks
                    .CmmcLevel2SpecialImplementationStates
                    .MfaRemoteAndPrivilegedOnly,

                Arty.Application.Frameworks
                    .CmmcLevel2SpecialImplementationStates
                    .MfaNotImplementedForAnyUsers,

                Arty.Application.Frameworks
                    .CmmcLevel2SpecialImplementationStates
                    .EncryptionEmployedButNotFipsValidated,

                Arty.Application.Frameworks
                    .CmmcLevel2SpecialImplementationStates
                    .EncryptionNotEmployed
            };

        Assert.All(
            values,
            value =>
                Assert.InRange(
                    value.Length,
                    1,
                    100));

        Assert.Equal(
            values.Length,
            values.Distinct(
                    StringComparer.Ordinal)
                .Count());
    }
}