namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationPublishedRecipeAdmissionLease
{
    private ArtimationConnectionAuthorityLease? _organizationProofConnection;
    private IReadOnlySet<Guid>? _ownedOrganizationFences;
    internal bool IsDisposed => _disposed;

    // Set only by the canonical resolver after every recorded Organization was freshly checked under its owned fence.
    internal void SetOrganizationProof(ArtimationConnectionAuthorityLease connection, IReadOnlySet<Guid> ownedOrganizations)
    {
        if (_disposed || _organizationProofConnection is not null || connection.IsDisposed || connection.IsCommitted ||
            ownedOrganizations.Any(id => id == Guid.Empty ||
                (id != connection.State.Descriptor.TargetOrganizationId && id != State.Recipe.OwnerOrganizationId)))
            throw new InvalidOperationException("The publication Organization proof is invalid.");
        _organizationProofConnection = connection;
        _ownedOrganizationFences = ownedOrganizations.ToHashSet();
    }

    internal bool HoldsOrganizationFence(Guid organizationId) => !_disposed &&
        _organizationProofConnection is { IsDisposed: false, IsCommitted: false } connection &&
        ((_ownedOrganizationFences?.Contains(organizationId) ?? false) ||
            (organizationId == connection.State.Descriptor.TargetOrganizationId && connection.HoldsTargetOrganizationFence));

    internal bool UsesConnectionProof(ArtimationConnectionAuthorityLease connection) => !_disposed &&
        ReferenceEquals(_organizationProofConnection, connection) && !connection.IsDisposed && !connection.IsCommitted;
}
