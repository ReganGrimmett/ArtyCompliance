namespace Arty.Api.Data.Tenant.Frameworks.Reconciliation;

public static class CmmcControlSourceContentBinder
{
    public static IReadOnlyList<
            CmmcBoundControlSourceContent>
        Bind(
            IReadOnlyCollection<CmmcWorkbookControl> controls,
            IReadOnlyCollection<CmmcAuthoritativeControlContent>
                authoritativeContent)
    {
        ArgumentNullException.ThrowIfNull(
            controls);

        ArgumentNullException.ThrowIfNull(
            authoritativeContent);

        var duplicateControl =
            controls
                .GroupBy(
                    x =>
                        x.FullControlId,
                    StringComparer.Ordinal)
                .FirstOrDefault(
                    x =>
                        x.Count() > 1);

        if (duplicateControl is not null)
        {
            throw new InvalidOperationException(
                $"Duplicate incoming Control '{duplicateControl.Key}' prevents source-content reconciliation.");
        }

        var duplicateSource =
            authoritativeContent
                .GroupBy(
                    x =>
                        x.FullControlId,
                    StringComparer.Ordinal)
                .FirstOrDefault(
                    x =>
                        x.Count() > 1);

        if (duplicateSource is not null)
        {
            throw new InvalidOperationException(
                $"Duplicate authoritative source row '{duplicateSource.Key}' prevents source-content reconciliation.");
        }

        var sourceByControlId =
            authoritativeContent
                .ToDictionary(
                    x =>
                        x.FullControlId,
                    StringComparer.Ordinal);

        var incomingIds =
            controls
                .Select(
                    x =>
                        x.FullControlId)
                .ToHashSet(
                    StringComparer.Ordinal);

        var extraSourceIds =
            sourceByControlId.Keys
                .Where(
                    x =>
                        !incomingIds.Contains(
                            x))
                .OrderBy(
                    x => x,
                    StringComparer.Ordinal)
                .ToArray();

        if (extraSourceIds.Length > 0)
        {
            throw new InvalidOperationException(
                $"Authoritative source content contains unknown Control ID(s): {string.Join(", ", extraSourceIds)}.");
        }

        var result =
            new List<
                CmmcBoundControlSourceContent>(
                controls.Count);

        foreach (
            var control
            in controls.OrderBy(
                x =>
                    x.DisplayOrder))
        {
            if (
                !sourceByControlId.TryGetValue(
                    control.FullControlId,
                    out var source))
            {
                throw new InvalidOperationException(
                    $"Authoritative source content is missing Control '{control.FullControlId}'.");
            }

            if (
                string.IsNullOrWhiteSpace(
                    source.Discussion) ||
                string.IsNullOrWhiteSpace(
                    source.FurtherDiscussion) ||
                string.IsNullOrWhiteSpace(
                    source.OfficialSourceDocument) ||
                string.IsNullOrWhiteSpace(
                    source.OfficialSourceUrl))
            {
                throw new InvalidOperationException(
                    $"Authoritative source content for '{control.FullControlId}' is incomplete.");
            }

            result.Add(
                new CmmcBoundControlSourceContent(
                    control,
                    source));
        }

        return result;
    }
}
