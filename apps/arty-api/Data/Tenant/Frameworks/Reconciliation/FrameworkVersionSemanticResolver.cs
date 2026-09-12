using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Frameworks.Reconciliation;

public static class
    FrameworkVersionSemanticRelationshipTypes
{
    public const string SemanticEquivalent =
        "SemanticEquivalent";
}

public static class FrameworkVersionSemanticResolver
{
    /// <summary>
    /// Returns the exact target Framework Version first, followed only
    /// by explicitly validated semantic-equivalent source versions
    /// whose bridge direction is Source -> Target.
    ///
    /// This is a live resolution facility. It does not mutate authored
    /// mappings, Assessment pins, evidence bindings, snapshots, or
    /// historical records.
    /// </summary>
    public static async Task<IReadOnlyList<Guid>>
        ResolveMappingSourceVersionIdsAsync(
            TenantDbContext db,
            Guid frameworkId,
            Guid targetFrameworkVersionId,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (
            frameworkId == Guid.Empty ||
            targetFrameworkVersionId == Guid.Empty
        )
        {
            throw new InvalidOperationException(
                "Framework and target Framework Version identifiers are required for semantic resolution.");
        }

        var targetExists =
            await db.FrameworkVersions
                .AsNoTracking()
                .AnyAsync(
                    version =>
                        version.Id ==
                            targetFrameworkVersionId &&
                        version.FrameworkId ==
                            frameworkId,
                    cancellationToken);

        if (!targetExists)
        {
            throw new InvalidOperationException(
                "The target Framework Version does not belong to the requested Framework.");
        }

        var bridges =
            await db.Set<
                    FrameworkVersionSemanticBridge>()
                .AsNoTracking()
                .Where(
                    bridge =>
                        bridge.FrameworkId ==
                            frameworkId &&
                        bridge.TargetFrameworkVersionId ==
                            targetFrameworkVersionId &&
                        bridge.RelationshipType ==
                            FrameworkVersionSemanticRelationshipTypes
                                .SemanticEquivalent)
                .OrderBy(
                    bridge =>
                        bridge.CreatedAtUtc)
                .ThenBy(
                    bridge =>
                        bridge.SourceFrameworkVersionId)
                .ToArrayAsync(
                    cancellationToken);

        if (bridges.Length == 0)
        {
            return new[]
            {
                targetFrameworkVersionId
            };
        }

        foreach (var bridge in bridges)
        {
            ValidateBridgeMetadata(
                bridge);
        }

        var sourceVersionIds =
            bridges
                .Select(
                    bridge =>
                        bridge.SourceFrameworkVersionId)
                .Distinct()
                .ToArray();

        var validSourceVersionIds =
            await db.FrameworkVersions
                .AsNoTracking()
                .Where(
                    version =>
                        sourceVersionIds.Contains(
                            version.Id) &&
                        version.FrameworkId ==
                            frameworkId)
                .Select(
                    version =>
                        version.Id)
                .ToArrayAsync(
                    cancellationToken);

        if (
            validSourceVersionIds.Length !=
            sourceVersionIds.Length
        )
        {
            throw new InvalidOperationException(
                "A semantic Framework Version bridge references a source version outside the requested Framework.");
        }

        return
            new[]
            {
                targetFrameworkVersionId
            }
            .Concat(
                sourceVersionIds)
            .Distinct()
            .ToArray();
    }

    private static void ValidateBridgeMetadata(
        FrameworkVersionSemanticBridge bridge)
    {
        if (
            bridge.FrameworkId == Guid.Empty ||
            bridge.SourceFrameworkVersionId ==
                Guid.Empty ||
            bridge.TargetFrameworkVersionId ==
                Guid.Empty ||
            bridge.SourceFrameworkVersionId ==
                bridge.TargetFrameworkVersionId ||
            bridge.SourceNodeCount <= 0 ||
            bridge.TargetNodeCount <= 0 ||
            bridge.MatchedLogicalNodeCount <= 0 ||
            bridge.SourceNodeCount !=
                bridge.TargetNodeCount ||
            bridge.SourceNodeCount !=
                bridge.MatchedLogicalNodeCount ||
            !IsSha256(
                bridge.SemanticFingerprint)
        )
        {
            throw new InvalidOperationException(
                "Persisted Framework Version semantic bridge metadata is invalid. Live semantic resolution fails closed.");
        }
    }

    private static bool IsSha256(
        string? value)
    {
        if (
            value is null ||
            value.Length != 64
        )
        {
            return false;
        }

        foreach (var character in value)
        {
            if (
                !Uri.IsHexDigit(
                    character)
            )
            {
                return false;
            }
        }

        return true;
    }
}