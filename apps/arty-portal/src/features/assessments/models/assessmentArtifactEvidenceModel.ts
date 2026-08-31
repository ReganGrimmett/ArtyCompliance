import type {
  CreateArtifactEvidenceRequestRequest,
} from '../../../services/api/artifactEvidenceRequests'

import type {
  LinkOrganizationArtifactToAssessmentRequest,
} from '../../../services/api/organizationArtifacts'

export type AssessmentArtifactEvidenceView =
  | 'overview'
  | 'evidenceRequests'
  | 'artifacts'
  | 'collections'
  | 'evidencePackage'
  | 'history'

export const assessmentArtifactEvidenceViews:
  ReadonlyArray<{
    id: AssessmentArtifactEvidenceView
    label: string
  }> = [
    {
      id: 'overview',
      label: 'Overview',
    },
    {
      id: 'evidenceRequests',
      label: 'Evidence Requests',
    },
    {
      id: 'artifacts',
      label: 'Artifacts',
    },
    {
      id: 'collections',
      label: 'Collections',
    },
    {
      id: 'evidencePackage',
      label: 'Evidence Package',
    },
    {
      id: 'history',
      label: 'History',
    },
  ]

export type AssessmentArtifactAddMethod =
  | 'upload'
  | 'existing'
  | 'artimation'
  | 'integration'
  | 'complianceOperations'
  | 'evidenceRequest'

export const assessmentArtifactAddMethods:
  ReadonlyArray<{
    id: AssessmentArtifactAddMethod
    label: string
    description: string
  }> = [
    {
      id: 'upload',
      label: 'Upload New Artifact',
      description:
        'Create governed Organization evidence through the secure upload pipeline.',
    },
    {
      id: 'existing',
      label: 'Select Existing Organization Artifact',
      description:
        'Reuse a canonical Artifact already owned by the Organization.',
    },
    {
      id: 'artimation',
      label: 'Collect Using Artimation',
      description:
        'Run an authorized governed collection for this Assessment context.',
    },
    {
      id: 'integration',
      label: 'Import From Integration',
      description:
        'Create or reuse governed evidence from an authorized integration.',
    },
    {
      id: 'complianceOperations',
      label: 'Generate From Compliance Operations',
      description:
        'Capture a governed point-in-time evidence snapshot from operational data.',
    },
    {
      id: 'evidenceRequest',
      label: 'Respond to Evidence Request',
      description:
        'Satisfy an existing canonical Evidence Request with governed evidence.',
    },
  ]

export type ObjectiveArtifactAction =
  | 'createEvidenceRequest'
  | 'linkExistingArtifact'
  | 'openAssessmentArtifacts'

export const objectiveArtifactActions:
  ReadonlyArray<{
    id: ObjectiveArtifactAction
    label: string
    description: string
  }> = [
    {
      id: 'createEvidenceRequest',
      label: 'Create Evidence Request',
      description:
        'Create a canonical Evidence Request with this Objective and parent Requirement context.',
    },
    {
      id: 'linkExistingArtifact',
      label: 'Link Existing Artifact',
      description:
        'Reuse an existing Organization-owned canonical Artifact by creating Assessment and Objective relationships.',
    },
    {
      id: 'openAssessmentArtifacts',
      label: 'Open Assessment Artifacts',
      description:
        'Open the Assessment Artifacts / Evidence workspace with this Objective context applied as filters.',
    },
  ]
export type ObjectiveArtifactContext = {
  organizationId: string
  assessmentId: string
  objectiveNodeId: string
  requirementNodeId?: string | null
  objectiveCode?: string | null
  requirementCode?: string | null
}

export type ObjectiveEvidenceRequestCommand = {
  organizationId: string
  assessmentId: string
  request:
    CreateArtifactEvidenceRequestRequest
}

export type ObjectiveExistingArtifactLinkCommand = {
  organizationId: string
  assessmentId: string
  request:
    LinkOrganizationArtifactToAssessmentRequest
}

function requireIdentity(
  value: string,
  label: string,
) {
  const normalized =
    value.trim()

  if (!normalized) {
    throw new Error(
      `${label} is required.`,
    )
  }

  return normalized
}

export function createObjectiveEvidenceRequestCommand(
  context: ObjectiveArtifactContext,
): ObjectiveEvidenceRequestCommand {
  const organizationId =
    requireIdentity(
      context.organizationId,
      'Organization identifier',
    )

  const assessmentId =
    requireIdentity(
      context.assessmentId,
      'Assessment identifier',
    )

  const objectiveNodeId =
    requireIdentity(
      context.objectiveNodeId,
      'Objective identifier',
    )

  const requirementNodeId =
    context.requirementNodeId?.trim() ||
    null

  const objectiveLabel =
    context.objectiveCode?.trim() ||
    'Assessment Objective'

  return {
    organizationId,
    assessmentId,
    request: {
      artifactDefinitionOwnerOrganizationId:
        null,
      artifactDefinitionId:
        null,
      artifactDefinitionVersionId:
        null,
      requirementNodeId,
      objectiveNodeIds: [
        objectiveNodeId,
      ],
      title:
        `Evidence for ${objectiveLabel}`,
      evidenceNeeded:
        'Provide governed evidence that supports this Assessment Objective.',
      description:
        null,
      expectedFormat:
        null,
      collectionMethod:
        null,
      assignedToUserId:
        null,
      priority:
        'Normal',
      dueAtUtc:
        null,
      notes:
        null,
    },
  }
}

export function createObjectiveExistingArtifactLinkCommand(
  context: ObjectiveArtifactContext,
  artifactVersionId?: string | null,
): ObjectiveExistingArtifactLinkCommand {
  const organizationId =
    requireIdentity(
      context.organizationId,
      'Organization identifier',
    )

  const assessmentId =
    requireIdentity(
      context.assessmentId,
      'Assessment identifier',
    )

  const objectiveNodeId =
    requireIdentity(
      context.objectiveNodeId,
      'Objective identifier',
    )

  const nodeIds =
    Array.from(
      new Set(
        [
          context.requirementNodeId?.trim(),
          objectiveNodeId,
        ].filter(
          (
            value,
          ): value is string =>
            Boolean(value),
        ),
      ),
    )

  const contextLabel =
    [
      context.requirementCode?.trim(),
      context.objectiveCode?.trim(),
    ]
      .filter(Boolean)
      .join(' / ')

  return {
    organizationId,
    assessmentId,
    request: {
      artifactVersionId:
        artifactVersionId?.trim() ||
        null,
      assessmentFrameworkNodeIds:
        nodeIds,
      linkReason:
        contextLabel
          ? `Linked from ${contextLabel}`
          : 'Linked from Assessment Objective',
    },
  }
}

export function createObjectiveArtifactFilter(
  context: ObjectiveArtifactContext,
) {
  return {
    assessmentId:
      requireIdentity(
        context.assessmentId,
        'Assessment identifier',
      ),
    requirementNodeId:
      context.requirementNodeId?.trim() ||
      null,
    objectiveNodeId:
      requireIdentity(
        context.objectiveNodeId,
        'Objective identifier',
      ),
  }
}

/*
 * Artifact relationship changes are not Objective determination
 * mutations. Any future automatic status transition requires a
 * separate explicit governed rule.
 */
export const artifactObjectiveMutationPolicy = {
  changesPreparationStatus: false,
  changesTrendingDetermination: false,
  changesFinalDetermination: false,
} as const