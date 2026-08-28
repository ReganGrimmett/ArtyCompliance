import type {
  AssessmentAssessorSelection,
  AssessmentConfiguration,
  ReplaceAssessmentAssessorsRequest,
  UpdateAssessmentConfigurationRequest,
} from '../../../services/api/assessmentConfiguration'

export type AssessmentConfigurationFormState = {
  tenantReviewDueDate: string
  readinessReviewDueDate: string
  artifactDueDate: string
  assessmentDate: string
  c3PaoOrganizationId: string
}

export type AssessmentAssessorDraft = {
  userId: string
  displayName: string
  email: string | null
  isLead: boolean
}

function dateInputValue(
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

function apiDateValue(
  value: string,
) {
  const normalized =
    value.trim()

  return normalized
    ? `${normalized}T12:00:00.000Z`
    : null
}

function comparableDate(
  value: string,
) {
  const normalized =
    value.trim()

  if (!normalized) {
    return null
  }

  return Number(
    normalized.replaceAll(
      '-',
      '',
    ),
  )
}

export function createAssessmentConfigurationForm(
  configuration: AssessmentConfiguration,
): AssessmentConfigurationFormState {
  return {
    tenantReviewDueDate:
      dateInputValue(
        configuration
          .tenantReviewDueDate,
      ),
    readinessReviewDueDate:
      dateInputValue(
        configuration
          .readinessReviewDueDate,
      ),
    artifactDueDate:
      dateInputValue(
        configuration
          .artifactDueDate,
      ),
    assessmentDate:
      dateInputValue(
        configuration
          .assessmentDate,
      ),
    c3PaoOrganizationId:
      configuration
        .c3PaoOrganizationId ??
      '',
  }
}

export function createAssessmentAssessorDrafts(
  configuration: AssessmentConfiguration,
): AssessmentAssessorDraft[] {
  return configuration.assessors.map(
    assessor => ({
      userId:
        assessor.userId,
      displayName:
        assessor.displayName,
      email:
        assessor.email,
      isLead:
        assessor.isLead,
    }),
  )
}

export function validateAssessmentConfigurationForm(
  form: AssessmentConfigurationFormState,
) {
  const orderedDates =
    [
      form.tenantReviewDueDate,
      form.readinessReviewDueDate,
      form.artifactDueDate,
      form.assessmentDate,
    ]
      .map(
        comparableDate,
      )
      .filter(
        (
          value,
        ): value is number =>
          value !== null,
      )

  for (
    let index = 1;
    index < orderedDates.length;
    index += 1
  ) {
    if (
      orderedDates[index] <
      orderedDates[index - 1]
    ) {
      return 'Assessment due dates must follow Tenant Review, Readiness Review, Artifact, then Assessment date order.'
    }
  }

  return null
}

export function validateAssessmentAssessorDrafts(
  assessors: AssessmentAssessorDraft[],
) {
  const userIds =
    assessors.map(
      assessor =>
        assessor.userId.trim(),
    )

  if (
    userIds.some(
      userId =>
        !userId,
    )
  ) {
    return 'Assessor user identifiers cannot be empty.'
  }

  if (
    new Set(
      userIds,
    ).size !==
    userIds.length
  ) {
    return 'The same assessor cannot be assigned more than once.'
  }

  if (
    assessors.filter(
      assessor =>
        assessor.isLead,
    ).length > 1
  ) {
    return 'Only one active assessor can be designated Lead.'
  }

  return null
}

export function buildUpdateAssessmentConfigurationRequest(
  configuration: AssessmentConfiguration,
  form: AssessmentConfigurationFormState,
): UpdateAssessmentConfigurationRequest {
  return {
    expectedConcurrencyToken:
      configuration
        .concurrencyToken,
    assessmentDate:
      apiDateValue(
        form.assessmentDate,
      ),
    tenantReviewDueDate:
      apiDateValue(
        form.tenantReviewDueDate,
      ),
    readinessReviewDueDate:
      apiDateValue(
        form.readinessReviewDueDate,
      ),
    artifactDueDate:
      apiDateValue(
        form.artifactDueDate,
      ),
    c3PaoOrganizationId:
      form.c3PaoOrganizationId
        .trim() ||
      null,
  }
}

export function buildReplaceAssessmentAssessorsRequest(
  configuration: AssessmentConfiguration,
  assessors: AssessmentAssessorDraft[],
): ReplaceAssessmentAssessorsRequest {
  const selections:
    AssessmentAssessorSelection[] =
      assessors.map(
        assessor => ({
          userId:
            assessor.userId.trim(),
          isLead:
            assessor.isLead,
        }),
      )

  return {
    expectedConcurrencyToken:
      configuration
        .concurrencyToken,
    assessors:
      selections,
  }
}