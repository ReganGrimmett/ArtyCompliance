import {
  createObjectiveArtifactFilter,
  type ObjectiveArtifactContext,
} from './assessmentArtifactEvidenceModel'

export type AssessmentArtifactContextSource =
  | 'assessment'
  | 'objective'
  | 'requirement'
  | 'evidenceRequest'

export type AssessmentArtifactContextFilters = {
  requirementNodeId: string | null
  objectiveNodeId: string | null
  artifactId: string | null
  evidenceRequestId: string | null
}

export type AssessmentArtifactContextNavigation = {
  section: 'evidence'
  source: AssessmentArtifactContextSource
  assessmentId: string
  filters: AssessmentArtifactContextFilters
}

function normalizeOptionalIdentity(
  value?: string | null,
) {
  const normalized =
    value?.trim()

  return normalized || null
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

/*
 * Objective Artifact navigation intentionally resolves to the
 * existing Assessment "evidence" section. "Artifacts / Evidence"
 * is its user-facing label; a parallel "artifacts" Assessment
 * section would create a second representation of the same
 * canonical object domain.
 */
export function createObjectiveAssessmentArtifactNavigation(
  context: ObjectiveArtifactContext,
): AssessmentArtifactContextNavigation {
  const projection =
    createObjectiveArtifactFilter(
      context,
    )

  return {
    section: 'evidence',
    source: 'objective',
    assessmentId:
      projection.assessmentId,
    filters: {
      requirementNodeId:
        projection.requirementNodeId,
      objectiveNodeId:
        projection.objectiveNodeId,
      artifactId:
        null,
      evidenceRequestId:
        null,
    },
  }
}

export function focusAssessmentArtifact(
  navigation:
    AssessmentArtifactContextNavigation,
  artifactId: string,
): AssessmentArtifactContextNavigation {
  return {
    ...navigation,
    filters: {
      ...navigation.filters,
      artifactId:
        requireIdentity(
          artifactId,
          'Artifact identifier',
        ),
    },
  }
}

export function focusAssessmentEvidenceRequest(
  navigation:
    AssessmentArtifactContextNavigation,
  evidenceRequestId: string,
): AssessmentArtifactContextNavigation {
  return {
    ...navigation,
    source:
      'evidenceRequest',
    filters: {
      ...navigation.filters,
      evidenceRequestId:
        requireIdentity(
          evidenceRequestId,
          'Evidence Request identifier',
        ),
    },
  }
}

export function createAssessmentArtifactNavigation(
  assessmentId: string,
  options?: {
    source?:
      AssessmentArtifactContextSource
    requirementNodeId?: string | null
    objectiveNodeId?: string | null
    artifactId?: string | null
    evidenceRequestId?: string | null
  },
): AssessmentArtifactContextNavigation {
  return {
    section:
      'evidence',
    source:
      options?.source ??
      'assessment',
    assessmentId:
      requireIdentity(
        assessmentId,
        'Assessment identifier',
      ),
    filters: {
      requirementNodeId:
        normalizeOptionalIdentity(
          options?.requirementNodeId,
        ),
      objectiveNodeId:
        normalizeOptionalIdentity(
          options?.objectiveNodeId,
        ),
      artifactId:
        normalizeOptionalIdentity(
          options?.artifactId,
        ),
      evidenceRequestId:
        normalizeOptionalIdentity(
          options?.evidenceRequestId,
        ),
    },
  }
}