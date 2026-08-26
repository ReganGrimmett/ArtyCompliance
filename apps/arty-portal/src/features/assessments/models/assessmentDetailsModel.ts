import type {
  AssessmentDetail,
  UpdateAssessmentRequest,
} from '../../../services/api/assessments'

export type AssessmentDetailsPatch = {
  name: string
  description: string
  assessmentType: string
  assessmentDate: string
  requireArtifactQaApproval:
    boolean | null
}

export function assessmentDateForInput(
  value: string | null,
) {
  if (!value) {
    return ''
  }

  return value.slice(
    0,
    10,
  )
}

function optionalText(
  value: string,
) {
  const normalized =
    value.trim()

  return normalized
    ? normalized
    : null
}

function normalizeAssessmentDate(
  value: string,
) {
  const normalized =
    value.trim()

  return normalized
    ? `${normalized}T00:00:00.000Z`
    : null
}

export function createAssessmentUpdateRequest(
  assessment: AssessmentDetail,
  patch: AssessmentDetailsPatch,
): UpdateAssessmentRequest {
  return {
    expectedConcurrencyToken:
      assessment.concurrencyToken,
    name:
      patch.name.trim(),
    description:
      optionalText(
        patch.description,
      ),
    assessmentType:
      patch.assessmentType.trim(),
    status:
      assessment.status,
    outcome:
      assessment.outcome,
    determination:
      assessment.determination,
    progressPercent:
      assessment.progressPercent,
    readinessPercent:
      assessment.readinessPercent,
    assessmentDate:
      normalizeAssessmentDate(
        patch.assessmentDate,
      ),
    requireArtifactQaApproval:
      patch.requireArtifactQaApproval,
    teamMembers:
      null,
    customFields:
      null,
  }
}
