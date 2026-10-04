using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Xunit;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationRecordingRecoveryTests
{
    [Fact]
    public void Snapshot_restart_retains_exact_receipt_and_can_continue_and_compile()
    {
        var context = Context();
        var original = new ArtimationVisualRecordingSession(context);
        var action = Action(1);
        var oldToken = original.ConcurrencyToken;
        var receipt = original.Append(context, oldToken, action);
        var restored = ArtimationVisualRecordingSession.Restore(original.Snapshot());
        Assert.Equal(receipt, restored.Append(context, oldToken, action));
        restored.Append(context, restored.ConcurrencyToken, Action(2));
        Assert.Contains("recorded-0002", restored.StopAndCompile(context, restored.ConcurrencyToken));
        var terminal = ArtimationVisualRecordingSession.Restore(restored.Snapshot());
        Assert.Throws<ArtimationValidationException>(() => terminal.Append(context, terminal.ConcurrencyToken, Action(3)));
    }

    [Theory]
    [InlineData("empty-token")]
    [InlineData("current-token")]
    [InlineData("sequence")]
    [InlineData("event-id")]
    [InlineData("node-id")]
    [InlineData("receipt-token")]
    [InlineData("hash")]
    [InlineData("input")]
    [InlineData("null-entry")]
    public void Corrupt_recovery_receipts_fail_closed(string mutation)
    {
        var context = Context();
        var original = new ArtimationVisualRecordingSession(context);
        original.Append(context, original.ConcurrencyToken, Action(1));
        var snapshot = original.Snapshot();
        var entry = snapshot.Entries[0];
        snapshot = mutation switch
        {
            "empty-token" => snapshot with { ConcurrencyToken = Guid.Empty },
            "current-token" => snapshot with { ConcurrencyToken = Guid.NewGuid() },
            "sequence" => snapshot with { Entries = [entry with { Action = entry.Action with { Sequence = 2 } }] },
            "event-id" => snapshot with { Entries = [entry with { Receipt = entry.Receipt with { ClientEventId = Guid.NewGuid() } }] },
            "node-id" => snapshot with { Entries = [entry with { Receipt = entry.Receipt with { NodeId = "other" } }] },
            "receipt-token" => snapshot with { Entries = [entry with { Receipt = entry.Receipt with { ConcurrencyToken = Guid.Empty } }] },
            "hash" => snapshot with { Entries = [entry with { Receipt = entry.Receipt with { EventFingerprint = new('a', 64) } }] },
            "input" => snapshot with { Entries = [entry with { Action = entry.Action with { InputsJson = """{"selector":"#changed"}""" } }] },
            "null-entry" => snapshot with { Entries = [null!] },
            _ => throw new InvalidOperationException()
        };
        Assert.Throws<ArtimationValidationException>(() => ArtimationVisualRecordingSession.Restore(snapshot));
    }

    [Fact]
    public void Empty_cancellation_is_recoverable_but_never_accepts_new_events()
    {
        var context = Context();
        var original = new ArtimationVisualRecordingSession(context);
        var cancelled = original.Cancel(context, original.ConcurrencyToken);
        Assert.True(cancelled.Stopped);
        Assert.Empty(cancelled.Entries);
        var restored = ArtimationVisualRecordingSession.Restore(cancelled);
        Assert.Throws<ArtimationValidationException>(() => restored.Append(context, restored.ConcurrencyToken, Action(1)));
    }

    [Fact]
    public void Snapshot_host_arrays_are_owned_and_do_not_mutate_running_state()
    {
        var context = Context();
        var original = new ArtimationVisualRecordingSession(context);
        var snapshot = original.Snapshot();
        ((string[])snapshot.Context.AllowedHosts)[0] = "other.example.test";
        original.Append(context, original.ConcurrencyToken, Action(1));
        Assert.Equal("portal.example.test", original.Snapshot().Context.AllowedHosts[0]);
    }

    private static ArtimationRecordedAction Action(int sequence) =>
        new(Guid.NewGuid(), sequence, "browser.click", """{"selector":"#go"}""");
    private static ArtimationRecordingContext Context()
    {
        var owner = Guid.NewGuid();
        var now = DateTime.UtcNow;
        return new(Guid.NewGuid(), Guid.NewGuid(), owner, owner, owner, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), new('a', 64), "portal", "Commercial", ["portal.example.test"], now, now.AddMinutes(10));
    }
}