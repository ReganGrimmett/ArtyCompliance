import {
  isServiceAccountReviewCadenceKey,
  serviceAccountReviewCadenceOptions,
  type ServiceAccountReviewCadenceKey,
} from './complianceOperationsServiceAccountReviewPolicyModel'
import {
  isComplianceServiceAccountSubtype,
  type ComplianceInventoryOwnerCandidate,
} from './complianceOperationsInventoryGovernanceModel'

export type ServiceAccountSchedulePolicy = Readonly<{
  isConfigured: boolean
  policyToken: string
  allowedCadences: readonly Readonly<{
    key: ServiceAccountReviewCadenceKey
    label: string
    recurrenceRule: string
  }>[]
  defaultReviewCadenceKey: ServiceAccountReviewCadenceKey | null
  governanceExpirationCadenceKey: ServiceAccountReviewCadenceKey | null
}>

export type ServiceAccountReviewScheduleInput = Readonly<{
  reviewAnchorUtc: string
  reviewCadenceKey: string
  expectedPolicyToken: string
}>

export type ServiceAccountReviewSchedulePreview = Readonly<{
  reviewAnchorUtc: string
  reviewCadenceKey: string
  nextReviewAtUtc: string
  governanceExpiresAtUtc: string | null
  evaluatedAtUtc: string
  policyToken: string
}>

export type ServiceAccountGovernanceForm = {
  purpose: string
  businessOwner: ComplianceInventoryOwnerCandidate | null
  technicalOwner: ComplianceInventoryOwnerCandidate | null
  associatedApplicationService: string
  interactiveSignInAllowed: '' | 'true' | 'false'
  expectedPrivilegeLevel: string
  expectedSystems: string
  reviewAnchorDate: string
  reviewCadence: string
  policyToken: string
  subtype: string
  notes: string
  exceptionJustification: string
  reason: string
}

function object(value: unknown): value is Record<string, unknown> {
  return value !== null && typeof value === 'object' && !Array.isArray(value)
}

export function readServiceAccountSchedulePolicy(value: unknown): ServiceAccountSchedulePolicy | null {
  if (!object(value) || typeof value.isConfigured !== 'boolean' ||
      typeof value.policyToken !== 'string' || !/^[a-f0-9]{64}$/.test(value.policyToken) ||
      !Array.isArray(value.allowedCadences)) return null
  const cadences: ServiceAccountSchedulePolicy['allowedCadences'][number][] = []
  for (const option of value.allowedCadences) {
    if (!object(option) || !isServiceAccountReviewCadenceKey(option.key) ||
        typeof option.label !== 'string' || !option.label.trim() ||
        typeof option.recurrenceRule !== 'string' ||
        serviceAccountReviewCadenceOptions.find(item => item.key === option.key)?.recurrenceRule !== option.recurrenceRule ||
        cadences.some(item => item.key === option.key)) return null
    cadences.push({ key: option.key, label: option.label, recurrenceRule: option.recurrenceRule })
  }
  const defaultKey = value.defaultReviewCadenceKey
  const expiration = value.governanceExpirationCadenceKey
  if (defaultKey !== null && !isServiceAccountReviewCadenceKey(defaultKey)) return null
  if (expiration !== null && !isServiceAccountReviewCadenceKey(expiration)) return null
  if (value.isConfigured) {
    if (defaultKey === null || !cadences.some(item => item.key === defaultKey)) return null
  } else if (cadences.length !== 0 || defaultKey !== null || expiration !== null) {
    return null
  }
  return {
    isConfigured: value.isConfigured,
    policyToken: value.policyToken,
    allowedCadences: cadences,
    defaultReviewCadenceKey: defaultKey,
    governanceExpirationCadenceKey: expiration,
  }
}

/** Treat the picker as a calendar date, not as a browser-local timestamp. */
export function serviceAccountReviewAnchorUtc(value: string): string | null {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(value)) return null
  const iso = `${value}T00:00:00.000Z`
  const parsed = new Date(iso)
  if (!Number.isFinite(parsed.getTime()) || parsed.toISOString() !== iso ||
      parsed.getUTCFullYear() < 1 || parsed.getUTCFullYear() > 9900) return null
  return iso
}

export function serviceAccountScheduleInput(
  form: Pick<ServiceAccountGovernanceForm, 'reviewAnchorDate' | 'reviewCadence' | 'policyToken'>,
  policy: ServiceAccountSchedulePolicy | null,
): ServiceAccountReviewScheduleInput | null {
  const anchor = serviceAccountReviewAnchorUtc(form.reviewAnchorDate)
  if (!policy?.isConfigured || !anchor || form.policyToken !== policy.policyToken ||
      !policy.allowedCadences.some(option => option.key === form.reviewCadence)) return null
  return { reviewAnchorUtc: anchor, reviewCadenceKey: form.reviewCadence, expectedPolicyToken: form.policyToken }
}

export function serviceAccountGovernanceFormErrors(
  form: ServiceAccountGovernanceForm,
  policy: ServiceAccountSchedulePolicy | null,
  confirm: boolean,
): Readonly<Record<string, string>> {
  const errors: Record<string, string> = {}
  if (!policy?.isConfigured) errors.reviewCadence = 'An administrator must configure Service Account Rules.'
  else if (!policy.allowedCadences.some(option => option.key === form.reviewCadence))
    errors.reviewCadence = 'Select an allowed review cadence.'
  if (!serviceAccountReviewAnchorUtc(form.reviewAnchorDate))
    errors.reviewAnchorDate = 'Select a valid review start date.'
  if (policy && form.policyToken !== policy.policyToken)
    errors.reviewCadence = 'The review policy changed. Reload the editor before submitting.'
  if (form.reason.trim().length > 2000) errors.reason = 'Use no more than 2000 characters.'
  for (const [key, maximum] of [
    ['purpose', 2000], ['associatedApplicationService', 500],
    ['expectedPrivilegeLevel', 200], ['notes', 4000], ['exceptionJustification', 4000],
  ] as const) {
    if (form[key].trim().length > maximum) errors[key] = `Use no more than ${maximum} characters.`
  }
  const systems = form.expectedSystems.split(/[,\n]/).map(value => value.trim()).filter(Boolean)
  if (systems.length > 100 || systems.some(value => value.length > 500))
    errors.expectedSystems = 'Use at most 100 systems and no more than 500 characters per system.'
  if (confirm) {
    if (!isComplianceServiceAccountSubtype(form.subtype)) errors.subtype = 'Select a Service Account subtype.'
    if (!form.purpose.trim()) errors.purpose = 'Purpose is required.'
    if (!form.businessOwner) errors.businessOwner = 'Select a Business Owner.'
    if (!form.technicalOwner) errors.technicalOwner = 'Select a Technical Owner.'
    if (!form.associatedApplicationService.trim()) errors.associatedApplicationService = 'Identify the application or service.'
    if (form.interactiveSignInAllowed !== 'true' && form.interactiveSignInAllowed !== 'false')
      errors.interactiveSignInAllowed = 'Select the interactive sign-in policy.'
    if (!form.expectedPrivilegeLevel.trim()) errors.expectedPrivilegeLevel = 'Expected privilege level is required.'
    if (systems.length === 0) errors.expectedSystems = 'Specify at least one expected system.'
  }
  return errors
}

export function readServiceAccountSchedulePreview(
  value: unknown,
  input: ServiceAccountReviewScheduleInput,
): ServiceAccountReviewSchedulePreview {
  if (!object(value) ||
      value.policyToken !== input.expectedPolicyToken ||
      value.reviewCadenceKey !== input.reviewCadenceKey ||
      typeof value.reviewAnchorUtc !== 'string' ||
      Date.parse(value.reviewAnchorUtc) !== Date.parse(input.reviewAnchorUtc) ||
      typeof value.nextReviewAtUtc !== 'string' || !Number.isFinite(Date.parse(value.nextReviewAtUtc)) ||
      typeof value.evaluatedAtUtc !== 'string' || !Number.isFinite(Date.parse(value.evaluatedAtUtc)) ||
      Date.parse(value.nextReviewAtUtc) <= Math.max(Date.parse(input.reviewAnchorUtc), Date.parse(value.evaluatedAtUtc)) ||
      (value.governanceExpiresAtUtc !== null &&
        (typeof value.governanceExpiresAtUtc !== 'string' || !Number.isFinite(Date.parse(value.governanceExpiresAtUtc)) ||
         Date.parse(value.governanceExpiresAtUtc) <= Math.max(Date.parse(input.reviewAnchorUtc), Date.parse(value.evaluatedAtUtc))))) {
    throw new Error('Arty returned an invalid or stale review schedule preview.')
  }
  return {
    reviewAnchorUtc: value.reviewAnchorUtc,
    reviewCadenceKey: input.reviewCadenceKey,
    nextReviewAtUtc: value.nextReviewAtUtc,
    governanceExpiresAtUtc: value.governanceExpiresAtUtc as string | null,
    evaluatedAtUtc: value.evaluatedAtUtc,
    policyToken: input.expectedPolicyToken,
  }
}
