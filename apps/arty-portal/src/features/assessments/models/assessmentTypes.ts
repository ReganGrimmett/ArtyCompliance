export const assessmentTypeOptions = [
  'Gap',
  'Mock',
  'Official',
  'Self-Assessment',
] as const

export type AssessmentTypeOption =
  typeof assessmentTypeOptions[number]

export function isAssessmentTypeOption(
  value: string,
): value is AssessmentTypeOption {
  return (
    assessmentTypeOptions as
      readonly string[]
  ).includes(
    value,
  )
}