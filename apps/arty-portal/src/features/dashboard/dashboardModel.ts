import type {
  AssessmentSummary,
} from '../../services/api/assessments'

import type {
  ArtySecurityContext,
  ArtyWorkspace,
} from '../../auth/ArtySessionContext'

export type DashboardAssessmentMetrics = {
  total: number
  active: number
  finalized: number
  averageProgressPercent: number | null
  averageReadinessPercent: number | null
}

function average(
  values: readonly number[],
) {
  if (values.length === 0) {
    return null
  }

  return Math.round(
    values.reduce(
      (sum, value) =>
        sum + value,
      0,
    ) / values.length,
  )
}

export function summarizeAssessments(
  assessments:
    readonly AssessmentSummary[],
): DashboardAssessmentMetrics {
  const active =
    assessments.filter(
      assessment =>
        !assessment.isFinalized,
    ).length

  const finalized =
    assessments.filter(
      assessment =>
        assessment.isFinalized,
    ).length

  const readiness =
    assessments
      .map(
        assessment =>
          assessment.readinessPercent,
      )
      .filter(
        (
          value,
        ): value is number =>
          value !== null,
      )

  const progress =
    assessments.map(
      assessment =>
        assessment.progressPercent,
    )

  return {
    total: assessments.length,
    active,
    finalized,

    averageProgressPercent:
      average(progress),

    averageReadinessPercent:
      average(readiness),
  }
}

function assessmentTimestamp(
  assessment: AssessmentSummary,
) {
  const value =
    assessment.updatedAtUtc ??
    assessment.createdAtUtc

  const parsed =
    Date.parse(value)

  return Number.isNaN(parsed)
    ? 0
    : parsed
}

export function recentAssessments(
  assessments:
    readonly AssessmentSummary[],
  limit = 5,
) {
  return assessments
    .slice()
    .sort(
      (left, right) =>
        assessmentTimestamp(right) -
        assessmentTimestamp(left),
    )
    .slice(
      0,
      Math.max(0, limit),
    )
}

export function providerClientWorkspaces(
  workspaces:
    readonly ArtyWorkspace[],
  context:
    ArtySecurityContext | null,
) {
  if (!context) {
    return []
  }

  const actorOrganizationId =
    context.actorOrganizationId ??
    (
      context.accessPath ===
        'DirectMember'
        ? context.targetOrganizationId
        : null
    )

  if (!actorOrganizationId) {
    return []
  }

  return workspaces
    .filter(
      workspace =>
        workspace.accessPath ===
          'ProviderDelegated' &&
        workspace.actorOrganizationId ===
          actorOrganizationId,
    )
    .slice()
    .sort(
      (left, right) =>
        left.targetOrganizationName
          .localeCompare(
            right.targetOrganizationName,
          ),
    )
}
