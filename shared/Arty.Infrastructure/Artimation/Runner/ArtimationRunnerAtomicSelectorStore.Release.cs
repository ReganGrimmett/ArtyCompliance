using System.Text.Json;

namespace Arty.Infrastructure.Artimation.Runner;

public sealed partial class ArtimationRunnerAtomicSelectorStore
{
    /// <summary>Offline release admission only. Never migrates unresolved claims or changes authority.</summary>
    public async Task RebindIdleReleaseAsync(ArtimationRunnerHostOptions previous,
        ArtimationRunnerHostOptions next, ArtimationRunnerCertificateOptions certificate, CancellationToken ct = default)
    {
        RequireReleaseAuthority(previous, next, certificate);
        await _gate.WaitAsync(ct);
        try
        {
            if (_disposed || _faulted || _configuration != ArtimationRunnerSelectorRules.ConfigurationFingerprint(previous, certificate))
                throw ArtimationRunnerPollingOptions.Error("state_unavailable");
            if (_state.Targets.Any(value => value.Phase != ArtimationRunnerSelectorRules.Idle))
                throw ArtimationRunnerPollingOptions.Error("release_not_idle");
            var configuration = ArtimationRunnerSelectorRules.ConfigurationFingerprint(next, certificate);
            if (configuration == _configuration) return;
            // Preserve revision/history. A release transition is not a new runner-state initialization.
            _state = _state with { Revision = checked(_state.Revision + 1), ConfigurationFingerprint = configuration };
            ArtimationRunnerSelectorRules.Require(_state, configuration, _targets);
            await InitializeAsync(ct);
            _configuration = configuration;
            // This old host cannot continue dispatch after changing its build binding.
            _faulted = true;
        }
        finally { _gate.Release(); }
    }

    public static void RequireReleaseAuthority(ArtimationRunnerHostOptions previous,
        ArtimationRunnerHostOptions next, ArtimationRunnerCertificateOptions certificate)
    {
        previous.Validate(); next.Validate(); certificate.Validate();
        var permitted = previous with { ApplicationVersion = next.ApplicationVersion, BuildSha256 = next.BuildSha256,
            AllowInteractiveMicrosoftAuthentication = next.AllowInteractiveMicrosoftAuthentication };
        if (JsonSerializer.Serialize(permitted) != JsonSerializer.Serialize(next))
            throw ArtimationRunnerPollingOptions.Error("release_authority_changed");
    }
}