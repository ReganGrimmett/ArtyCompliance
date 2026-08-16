using Arty.Application.Artifacts;

namespace Arty.Api.Data.Tenant.Entities;

/*
 * Applicability categories are intentionally distinct from
 * Technology Registry products/assets.
 *
 * Technology Registry answers:
 * "What technology/product exists?"
 *
 * In-Scope Technology answers:
 * "For which broad technology applicability category does
 * this Artifact Definition or assessment requirement apply?"
 */
public sealed class InScopeTechnologyDefinition
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public string StableKey { get; set; } =
        string.Empty;

    public string Name { get; set; } =
        string.Empty;

    public string? Description { get; set; }

    public string SourceType { get; set; } =
        ApplicabilityDefinitionSourceTypes.Organization;

    /*
     * The target tenant database owns this record.
     */
    public Guid TargetOrganizationId { get; set; }

    /*
     * Null only for Arty-owned built-in presets.
     *
     * Provider-authored values preserve the provider actor
     * identity while still being stored inside the client's
     * target tenant boundary.
     */
    public Guid? OwnerOrganizationId { get; set; }

    public bool IsBuiltIn { get; set; }

    public bool IsEnabled { get; set; } =
        true;

    public bool IsArchived { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Guid? CreatedByUserId { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }
}

public sealed class ServiceAgreementDefinition
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public string StableKey { get; set; } =
        string.Empty;

    public string Name { get; set; } =
        string.Empty;

    public string? Description { get; set; }

    /*
     * Service Agreements are never Arty-built-in.
     * They are Provider or Organization authored.
     */
    public string SourceType { get; set; } =
        ApplicabilityDefinitionSourceTypes.Organization;

    public Guid TargetOrganizationId { get; set; }

    public Guid OwnerOrganizationId { get; set; }

    public bool IsEnabled { get; set; } =
        true;

    public bool IsArchived { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Guid? CreatedByUserId { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }
}

/*
 * Each published Artifact Definition version receives an
 * explicit applicability rule.
 *
 * No missing-row or empty-list behavior is allowed to imply
 * unrestricted applicability.
 */
public sealed class ArtifactDefinitionApplicabilityRule
{
    public Guid ArtifactDefinitionVersionId { get; set; }

    public string TechnologyMode { get; set; } =
        ArtifactApplicabilityModes.Unrestricted;

    public string ServiceAgreementMode { get; set; } =
        ArtifactApplicabilityModes.Unrestricted;
}

/*
 * Canonical authoritative mapping:
 *
 * Artifact Definition Version
 *            many-to-many
 * Framework Control / Requirement
 *
 * Framework/domain-wide applicability is deliberately absent.
 */
public sealed class ArtifactDefinitionTechnologyApplicability
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ArtifactDefinitionVersionId { get; set; }

    public Guid InScopeTechnologyDefinitionId { get; set; }
}

public sealed class ArtifactDefinitionServiceAgreementApplicability
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ArtifactDefinitionVersionId { get; set; }

    public Guid ServiceAgreementDefinitionId { get; set; }
}

/*
 * Tenant-level governance.
 *
 * When a section is required, new Artifact Definition
 * publications must use Restricted mode with at least one
 * explicit association for that dimension.
 */
public sealed class ArtifactApplicabilitySettings
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public bool RequireTechnologyAssociations { get; set; }

    public bool RequireServiceAgreementAssociations { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Guid? UpdatedByUserId { get; set; }

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

/*
 * Assessment-level baseline technology scope.
 *
 * Snapshot fields preserve historical meaning after catalog
 * edits or archival.
 */
public sealed class AssessmentInScopeTechnology
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid InScopeTechnologyDefinitionId { get; set; }

    public string StableKeySnapshot { get; set; } =
        string.Empty;

    public string NameSnapshot { get; set; } =
        string.Empty;

    public string SourceTypeSnapshot { get; set; } =
        string.Empty;

    public Guid? OwnerOrganizationIdSnapshot { get; set; }

    public bool IsInScope { get; set; } =
        true;

    public string? ScopeReason { get; set; }

    public Guid? AddedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime AddedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

/*
 * A requirement/control may override assessment-level
 * technology scope.
 *
 * This preserves the requirement-specific applicability
 * requirement without modifying the Technology Registry.
 */
public sealed class AssessmentRequirementTechnologyScopeRule
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid AssessmentFrameworkNodeId { get; set; }

    public Guid LogicalNodeIdSnapshot { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}
public sealed class AssessmentRequirementTechnologyScope
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid AssessmentFrameworkNodeId { get; set; }

    public Guid LogicalNodeIdSnapshot { get; set; }

    public Guid InScopeTechnologyDefinitionId { get; set; }

    public string StableKeySnapshot { get; set; } =
        string.Empty;

    public string NameSnapshot { get; set; } =
        string.Empty;

    public bool IsInScope { get; set; }

    public string? ScopeReason { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class AssessmentServiceAgreement
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid ServiceAgreementDefinitionId { get; set; }

    public string StableKeySnapshot { get; set; } =
        string.Empty;

    public string NameSnapshot { get; set; } =
        string.Empty;

    public string SourceTypeSnapshot { get; set; } =
        string.Empty;

    public Guid OwnerOrganizationIdSnapshot { get; set; }

    public string? ScopeReason { get; set; }

    public Guid? AddedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime AddedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}