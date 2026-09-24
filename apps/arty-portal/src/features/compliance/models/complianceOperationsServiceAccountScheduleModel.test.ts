import { describe, expect, it } from 'vitest'
import {
  readServiceAccountSchedulePolicy,
  serviceAccountReviewAnchorUtc,
  serviceAccountScheduleInput,
  serviceAccountGovernanceFormErrors,
  readServiceAccountSchedulePreview,
  type ServiceAccountGovernanceForm,
} from './complianceOperationsServiceAccountScheduleModel'
import {
  withServiceAccountGovernanceExpiration,
  resetServiceAccountReviewPolicy,
  serviceAccountReviewPolicySaveError,
} from './complianceOperationsServiceAccountReviewPolicyModel'

const token = 'a'.repeat(64)
const configuration = {
  isConfigured: true, policyToken: token,
  allowedCadences: [
    { key: 'Monthly', label: 'Monthly', recurrenceRule: 'FREQ=MONTHLY;INTERVAL=1' },
    { key: 'Quarterly', label: 'Quarterly', recurrenceRule: 'FREQ=MONTHLY;INTERVAL=3' },
  ],
  defaultReviewCadenceKey: 'Monthly',
  governanceExpirationCadenceKey: 'Annual',
}
const owner = { id: '11111111-1111-4111-8111-111111111111', displayName: 'Owner', userPrincipalName: null, email: null }
const ready = (): ServiceAccountGovernanceForm => ({
  purpose: 'Automation', businessOwner: owner, technicalOwner: owner,
  associatedApplicationService: 'Arty', interactiveSignInAllowed: 'false',
  expectedPrivilegeLevel: 'Standard', expectedSystems: 'Entra, Azure',
  reviewAnchorDate: '2026-01-15', reviewCadence: 'Monthly', policyToken: token,
  subtype: 'Automation', notes: '', exceptionJustification: '', reason: '',
})

describe('Service Account policy-bound scheduling form', () => {
  it('reads only executable permitted server cadences', () => {
    expect(readServiceAccountSchedulePolicy(configuration)?.allowedCadences).toHaveLength(2)
    expect(readServiceAccountSchedulePolicy({
      ...configuration,
      allowedCadences: [{ key: 'Monthly', label: 'Monthly', recurrenceRule: 'FREQ=DAILY' }],
    })).toBeNull()
  })
  it('keeps an unconfigured policy explicit', () => {
    const policy = readServiceAccountSchedulePolicy({
      ...configuration, isConfigured: false, allowedCadences: [],
      defaultReviewCadenceKey: null, governanceExpirationCadenceKey: null,
    })
    expect(policy?.isConfigured).toBe(false)
    expect(serviceAccountScheduleInput(ready(), policy)).toBeNull()
  })
  it('creates the UTC anchor without a local-time conversion', () => {
    expect(serviceAccountReviewAnchorUtc('2026-01-15')).toBe('2026-01-15T00:00:00.000Z')
  })
  it.each(['2026-02-30', 'not-a-date', '', '2026-01-15T12:00:00Z', '0000-01-01'])(
    'rejects an invalid date %s', date => expect(serviceAccountReviewAnchorUtc(date)).toBeNull(),
  )
  it('requires explicit replacement of a disallowed stored cadence', () => {
    expect(serviceAccountScheduleInput({ ...ready(), reviewCadence: 'Weekly' },
      readServiceAccountSchedulePolicy(configuration))).toBeNull()
  })
  it('does not upgrade a draft to a newer policy token', () => {
    expect(serviceAccountScheduleInput(ready(),
      readServiceAccountSchedulePolicy({ ...configuration, policyToken: 'b'.repeat(64) }))).toBeNull()
  })
  it('allows complete confirmation while keeping optional explanations optional', () => {
    expect(serviceAccountGovernanceFormErrors(ready(), readServiceAccountSchedulePolicy(configuration), true)).toEqual({})
  })
  it('keeps incomplete metadata editable but refuses incomplete confirmation', () => {
    const form = { ...ready(), purpose: '', businessOwner: null, technicalOwner: null,
      associatedApplicationService: '', interactiveSignInAllowed: '' as const,
      expectedPrivilegeLevel: '', expectedSystems: '', subtype: '' }
    expect(serviceAccountGovernanceFormErrors(form, readServiceAccountSchedulePolicy(configuration), false)).toEqual({})
    expect(Object.keys(serviceAccountGovernanceFormErrors(
      form, readServiceAccountSchedulePolicy(configuration), true,
    ))).toEqual(expect.arrayContaining([
      'subtype', 'purpose', 'businessOwner', 'technicalOwner', 'associatedApplicationService',
      'interactiveSignInAllowed', 'expectedPrivilegeLevel', 'expectedSystems',
    ]))
  })
  it('requires canonical subtype values rather than labels', () => {
    expect(serviceAccountGovernanceFormErrors(
      { ...ready(), subtype: 'Automation Account' }, readServiceAccountSchedulePolicy(configuration), true,
    ).subtype).toBeTruthy()
  })
  it('accepts a preview only for the requested policy and anchor', () => {
    const input = serviceAccountScheduleInput(ready(), readServiceAccountSchedulePolicy(configuration))!
    const preview = {
      reviewAnchorUtc: '2026-01-15T00:00:00Z', reviewCadenceKey: 'Monthly',
      nextReviewAtUtc: '2026-02-15T00:00:00Z', governanceExpiresAtUtc: null,
      evaluatedAtUtc: '2026-01-15T10:00:00Z', policyToken: token,
    }
    expect(readServiceAccountSchedulePreview(preview, input).nextReviewAtUtc).toBe(preview.nextReviewAtUtc)
    expect(() => readServiceAccountSchedulePreview({ ...preview, policyToken: 'b'.repeat(64) }, input)).toThrow()
    expect(() => readServiceAccountSchedulePreview({ ...preview, nextReviewAtUtc: '2026-01-01T00:00:00Z' }, input)).toThrow()
  })
  it('keeps expiration administrative and explicitly resettable', () => {
    const config = { allowedReviewCadenceKeys: ['Monthly'], defaultReviewCadenceKey: 'Monthly' }
    const result = withServiceAccountGovernanceExpiration(config, 'Annual')
    expect(result.governanceExpirationCadenceKey).toBe('Annual')
    expect(serviceAccountReviewPolicySaveError(result)).toBeNull()
    expect(resetServiceAccountReviewPolicy(result).governanceExpirationCadenceKey).toBeNull()
  })
  it('fails closed on malformed expiration policy', () => {
    expect(serviceAccountReviewPolicySaveError({
      allowedReviewCadenceKeys: ['Monthly'], defaultReviewCadenceKey: 'Monthly',
      governanceExpirationCadenceKey: 'Unknown',
    })).toBeTruthy()
  })
})
