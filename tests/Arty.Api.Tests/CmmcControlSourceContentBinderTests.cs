using Arty.Api.Data.Tenant.Frameworks.Reconciliation;

namespace Arty.Api.Tests.Frameworks;

public sealed class CmmcControlSourceContentBinderTests
{
    [Fact]
    public void SourceContent_IsJoinedByFullControlId_NotRowPosition()
    {
        var controlIds =
            new[]
            {
                "AC.L2-3.1.1",
                "AT.L2-3.2.1",
                "CA.L2-3.12.1",
                "CM.L2-3.4.1",
                "IA.L2-3.5.1"
            };

        var controls =
            controlIds
                .Select(
                    (
                        id,
                        index
                    ) =>
                        Control(
                            id,
                            index + 1))
                .ToArray();

        var authoritative =
            new[]
            {
                Source(
                    "IA.L2-3.5.1"),
                Source(
                    "CM.L2-3.4.1"),
                Source(
                    "AC.L2-3.1.1"),
                Source(
                    "CA.L2-3.12.1"),
                Source(
                    "AT.L2-3.2.1")
            };

        var result =
            CmmcControlSourceContentBinder
                .Bind(
                    controls,
                    authoritative);

        Assert.Equal(
            controlIds,
            result
                .Select(
                    x =>
                        x.Control
                            .FullControlId));

        Assert.All(
            result,
            value =>
            {
                Assert.Equal(
                    $"DISCUSSION::{value.Control.FullControlId}",
                    value.AuthoritativeContent
                        .Discussion);

                Assert.Equal(
                    $"FURTHER::{value.Control.FullControlId}",
                    value.AuthoritativeContent
                        .FurtherDiscussion);
            });
    }

    [Fact]
    public void MissingAuthoritativeControlSource_FailsClosed()
    {
        var controls =
            new[]
            {
                Control(
                    "AC.L2-3.1.1",
                    1),

                Control(
                    "CM.L2-3.4.1",
                    2)
            };

        var exception =
            Assert.Throws<
                InvalidOperationException>(
                    () =>
                        CmmcControlSourceContentBinder
                            .Bind(
                                controls,
                                new[]
                                {
                                    Source(
                                        "AC.L2-3.1.1")
                                }));

        Assert.Contains(
            "CM.L2-3.4.1",
            exception.Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void DuplicateAuthoritativeControlSource_FailsClosed()
    {
        var control =
            Control(
                "AC.L2-3.1.1",
                1);

        var exception =
            Assert.Throws<
                InvalidOperationException>(
                    () =>
                        CmmcControlSourceContentBinder
                            .Bind(
                                new[]
                                {
                                    control
                                },
                                new[]
                                {
                                    Source(
                                        control.FullControlId),

                                    Source(
                                        control.FullControlId)
                                }));

        Assert.Contains(
            "Duplicate authoritative source row",
            exception.Message,
            StringComparison.Ordinal);
    }

    private static CmmcWorkbookControl Control(
        string fullControlId,
        int order)
    {
        var domain =
            fullControlId[..2];

        var number =
            fullControlId[
                (
                    fullControlId.IndexOf(
                        '-',
                        StringComparison.Ordinal) +
                    1
                )..];

        return new CmmcWorkbookControl(
            "CMMC",
            "L2",
            "Rev 2",
            domain,
            domain,
            number,
            fullControlId,
            fullControlId,
            $"Requirement::{fullControlId}",
            "1",
            $"UNTRUSTED::{fullControlId}",
            $"UNTRUSTED-FURTHER::{fullControlId}",
            null,
            order,
            null,
            null,
            "1",
            "1",
            "1",
            "1",
            "Source",
            "https://example.invalid");
    }

    private static CmmcAuthoritativeControlContent
        Source(
            string fullControlId)
    {
        return new CmmcAuthoritativeControlContent(
            fullControlId,
            $"DISCUSSION::{fullControlId}",
            $"FURTHER::{fullControlId}",
            "1-2",
            "1",
            "1",
            "1-2",
            "CMMC Assessment Guide - Level 2",
            "https://example.invalid/official");
    }
}
