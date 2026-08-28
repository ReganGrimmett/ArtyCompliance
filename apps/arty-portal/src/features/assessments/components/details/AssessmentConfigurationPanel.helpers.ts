import type {
  AssessmentC3PaoOption,
  AssessmentConfiguration,
  AssessmentDirectoryUser,
} from '../../../../services/api/assessmentConfiguration'

export function mergeAssessmentC3PaoOptions(
  options: AssessmentC3PaoOption[],
  configuration: AssessmentConfiguration,
) {
  const byId =
    new Map<
      string,
      AssessmentC3PaoOption
    >()

  for (const option of options) {
    byId.set(
      option.organizationId,
      option,
    )
  }

  if (
    configuration.c3PaoOrganizationId &&
    !byId.has(
      configuration.c3PaoOrganizationId,
    )
  ) {
    byId.set(
      configuration.c3PaoOrganizationId,
      {
        organizationId:
          configuration.c3PaoOrganizationId,
        name:
          configuration
            .c3PaoOrganizationName ??
          'Assigned C3PAO',
      },
    )
  }

  return Array.from(
    byId.values(),
  ).sort(
    (left, right) =>
      left.name.localeCompare(
        right.name,
      ),
  )
}

export function mergeAssessmentAssessorOptions(
  options: AssessmentDirectoryUser[],
  configuration: AssessmentConfiguration,
) {
  const byId =
    new Map<
      string,
      AssessmentDirectoryUser
    >()

  for (const option of options) {
    byId.set(
      option.userId,
      option,
    )
  }

  for (
    const assessor
    of configuration.assessors
  ) {
    if (
      !byId.has(
        assessor.userId,
      )
    ) {
      byId.set(
        assessor.userId,
        {
          userId:
            assessor.userId,
          displayName:
            assessor.displayName,
          email:
            assessor.email,
          source:
            'CurrentAssignment',
          isActive:
            true,
        },
      )
    }
  }

  return Array.from(
    byId.values(),
  ).sort(
    (left, right) =>
      left.displayName.localeCompare(
        right.displayName,
      ),
  )
}