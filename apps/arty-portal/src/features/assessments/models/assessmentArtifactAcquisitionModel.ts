export const assessmentArtifactAcquisitionMethods = [
  {
    id: 'upload',
    label: 'Secure Upload',
    description:
      'Upload a governed Artifact candidate through the secure acquisition workflow.',
  },
  {
    id: 'artimation',
    label: 'Collect Using Artimation',
    description:
      'Generate or collect an Artifact through Artimation.',
  },
  {
    id: 'integration',
    label: 'Import From Integration',
    description:
      'Import an Artifact candidate from an authorized integration source.',
  },
  {
    id: 'existing',
    label: 'Select Existing Organization Artifact',
    description:
      'Reuse an existing Organization Artifact without cloning.',
  },
  {
    id: 'evidenceRequest',
    label: 'Create Evidence Request',
    description:
      'Create an Evidence Request workflow for Artifact acquisition.',
  },
  {
    id: 'complianceOperations',
    label: 'Generate From Compliance Operations',
    description:
      'Generate an Artifact through Compliance Operations workflows.',
  },
] as const

export type AssessmentArtifactAcquisitionMethod =
  typeof assessmentArtifactAcquisitionMethods[number]['id']

export type EvidenceReadinessState =
  | 'Complete'
  | 'Partial'
  | 'Missing'
  | 'NeedsReview'
export type EvidenceExchangeLifecycleState =
  | 'Draft'
  | 'Requested'
  | 'AwaitingOrganization'
  | 'Submitted'
  | 'Review'
  | 'Accepted'
  | 'Rejected'
  | 'Cancelled'
export type EvidenceExchangeState =
  | 'Requested'
  | 'AwaitingOrganizationResponse'
  | 'Submitted'
  | 'UnderReview'
  | 'Accepted'
  | 'Rejected'
  | 'Cancelled'
export type AssessmentArtifactAcquisitionWorkflowState =
  | 'Available'
  | 'Started'
  | 'Pending'
  | 'Completed'
  | 'Failed'
export interface AssessmentArtifactAcquisitionCommand {
  readonly method:
    AssessmentArtifactAcquisitionMethod

  readonly organizationId: string

  readonly assessmentId: string

  readonly requirementNodeId: string | null

  readonly objectiveNodeId: string | null

  readonly requestedByUserId: string
}

export const createsTrustedEvidenceImmediately =
  false

export const requiresArtifactLifecyclePromotion =
  true
export interface AssessmentArtifactAcquisitionAction {
  method:
    AssessmentArtifactAcquisitionMethod
  label:
    string
  description:
    string
  requiresArtifactSelection:
    boolean
  requiresEvidenceRequest:
    boolean
}

export const assessmentArtifactAcquisitionActions:
  AssessmentArtifactAcquisitionAction[] =
[
  {
    method: 'upload',
    label: 'Upload Artifact',
    description: 'Upload a governed Artifact through the approved acquisition workflow.',
    requiresArtifactSelection: false,
    requiresEvidenceRequest: false,
  },
  {
    method: 'existing',
    label: 'Select Existing Organization Artifact',
    description: 'Reuse an existing Organization Artifact without cloning.',
    requiresArtifactSelection: true,
    requiresEvidenceRequest: false,
  },
  {
    method: 'artimation',
    label: 'Artimation',
    description: 'Acquire Artifact through Artimation automation.',
    requiresArtifactSelection: false,
    requiresEvidenceRequest: false,
  },
  {
    method: 'integration',
    label: 'Integration',
    description: 'Acquire Artifact through approved integration providers.',
    requiresArtifactSelection: false,
    requiresEvidenceRequest: false,
  },
  {
    method: 'complianceOperations',
    label: 'Compliance Operations',
    description: 'Route Artifact acquisition through Compliance Operations.',
    requiresArtifactSelection: false,
    requiresEvidenceRequest: false,
  },
  {
    method: 'evidenceRequest',
    label: 'Evidence Request',
    description: 'Create an Evidence Request workflow.',
    requiresArtifactSelection: false,
    requiresEvidenceRequest: true,
  },
]
export type ArtifactEvidenceWorkspaceState =
  | 'Loading'
  | 'Ready'
  | 'Incomplete'
  | 'Complete'
  | 'Restricted'

export type ObjectiveEvidenceCoverageState =
  | 'Covered'
  | 'Partial'
  | 'Missing'
  | 'NeedsReview'

export type EvidenceReadinessRollupState =
  | 'Ready'
  | 'AtRisk'
  | 'Incomplete'
  | 'Missing'

export interface EvidenceReadinessRollup {
  readonly domainCount: number
  readonly controlCount: number
  readonly objectiveCount: number
  readonly readyCount: number
  readonly incompleteCount: number
  readonly missingCount: number
}

export type AssessmentEvidenceWorkspaceState =
  | 'Loading'
  | 'Ready'
  | 'Empty'
  | 'Error'
  | 'Restricted'

export type ArtifactWorkspaceAccessState =
  | 'Authorized'
  | 'ReadOnly'
  | 'Restricted'

export interface ArtifactWorkspaceIntegritySummary {
  readonly artifactCount: number
  readonly requestCount: number
  readonly relationshipIntegrity: 'Valid' | 'NeedsReview'
}

export type AssessmentWorkspaceReadinessState =
  | 'Ready'
  | 'NeedsAttention'
  | 'Incomplete'

export interface AssessmentWorkspaceReadinessSummary {
  readonly requirementsReady: number
  readonly evidenceReady: number
  readonly objectivesPending: number
}

export type AssessmentWorkspaceIntegrityState =
  | 'Valid'
  | 'NeedsReview'
  | 'Restricted'

export interface AssessmentWorkspaceIntegritySummary {
  readonly artifactIntegrity: 'Valid' | 'NeedsReview'
  readonly navigationModel: 'Workspace' | 'Route'
  readonly tenantBoundary: 'Validated' | 'Unknown'
}

export interface ArtifactGuiHardeningSummary {
  readonly lifecycleVisibility: 'Visible' | 'Restricted'
  readonly evidenceRelationship: 'Linked' | 'Pending'
  readonly tenantBoundary: 'Validated' | 'Restricted'
}
