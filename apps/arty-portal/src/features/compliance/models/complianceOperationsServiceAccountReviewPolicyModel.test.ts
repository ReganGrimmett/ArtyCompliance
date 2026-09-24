import { describe, expect, it } from 'vitest'
import {
  readServiceAccountReviewPolicy,
  resetServiceAccountReviewPolicy,
  serviceAccountReviewCadenceOptions,
  serviceAccountReviewPolicySaveError,
  serviceAccountReviewPolicySummary,
  withServiceAccountAllowedReviewCadences,
  withServiceAccountDefaultReviewCadence,
} from './complianceOperationsServiceAccountReviewPolicyModel'

const configured = {
  allowedReviewCadenceKeys: ['Monthly', 'Quarterly'],
  defaultReviewCadenceKey: 'Monthly',
}

describe('Service Account tenant review policy', () => {
  it('retains the supported cadence catalog and calendar rules', () => {
    expect(serviceAccountReviewCadenceOptions).toEqual([
      { key: 'Weekly', label: 'Weekly', recurrenceRule: 'FREQ=WEEKLY;INTERVAL=1' },
      { key: 'Biweekly', label: 'Every two weeks', recurrenceRule: 'FREQ=WEEKLY;INTERVAL=2' },
      { key: 'Monthly', label: 'Monthly', recurrenceRule: 'FREQ=MONTHLY;INTERVAL=1' },
      { key: 'Quarterly', label: 'Quarterly', recurrenceRule: 'FREQ=MONTHLY;INTERVAL=3' },
      { key: 'SemiAnnual', label: 'Every six months', recurrenceRule: 'FREQ=MONTHLY;INTERVAL=6' },
      { key: 'Annual', label: 'Annually', recurrenceRule: 'FREQ=YEARLY;INTERVAL=1' },
    ])
  })

  it('does not invent defaults for legacy settings', () => {
    const result = readServiceAccountReviewPolicy({})
    expect(result.status).toBe('unconfigured')
    expect(result.allowedReviewCadenceKeys).toEqual([])
    expect(result.defaultReviewCadenceKey).toBeNull()
    expect(serviceAccountReviewPolicySaveError({})).toBeNull()
  })

  it('accepts an explicitly unconfigured policy', () => {
    expect(readServiceAccountReviewPolicy({
      allowedReviewCadenceKeys: [],
      defaultReviewCadenceKey: null,
    }).status).toBe('unconfigured')
  })

  it('reads a configured policy in stable catalog order', () => {
    const result = readServiceAccountReviewPolicy({
      allowedReviewCadenceKeys: ['Annual', 'Weekly', 'Monthly'],
      defaultReviewCadenceKey: ' Monthly ',
    })
    expect(result.status).toBe('ready')
    expect(result.allowedReviewCadenceKeys).toEqual(['Weekly', 'Monthly', 'Annual'])
    expect(result.defaultReviewCadenceKey).toBe('Monthly')
    expect(serviceAccountReviewPolicySaveError(configured)).toBeNull()
  })

  it('requires an explicit default after the first cadence selection', () => {
    const value = withServiceAccountAllowedReviewCadences({}, ['Monthly'])
    expect(value.defaultReviewCadenceKey).toBeNull()
    expect(readServiceAccountReviewPolicy(value).status).toBe('incomplete')
    expect(serviceAccountReviewPolicySaveError(value)).toBeTruthy()
  })

  it('does not replace a removed default with another cadence', () => {
    const value = withServiceAccountAllowedReviewCadences(configured, ['Quarterly'])
    expect(value.defaultReviewCadenceKey).toBeNull()
    expect(readServiceAccountReviewPolicy(value).status).toBe('incomplete')
  })

  it('preserves a default while it remains explicitly allowed', () => {
    const value = withServiceAccountAllowedReviewCadences(
      configured, ['Annual', 'Monthly', 'Quarterly'],
    )
    expect(value.defaultReviewCadenceKey).toBe('Monthly')
    expect(value.allowedReviewCadenceKeys).toEqual(['Monthly', 'Quarterly', 'Annual'])
  })

  it('rejects a default outside the allowed set', () => {
    expect(() => withServiceAccountDefaultReviewCadence(configured, 'Annual')).toThrow()
    expect(readServiceAccountReviewPolicy({
      ...configured, defaultReviewCadenceKey: 'Annual',
    }).status).toBe('incomplete')
  })

  it('allows an explicit replacement default without mutating its input', () => {
    const next = withServiceAccountDefaultReviewCadence(configured, 'Quarterly')
    expect(next.defaultReviewCadenceKey).toBe('Quarterly')
    expect(configured.defaultReviewCadenceKey).toBe('Monthly')
    expect(configured.allowedReviewCadenceKeys).toEqual(['Monthly', 'Quarterly'])
  })

  it('preserves detection and exclusion settings on policy edits', () => {
    const value = {
      ...configured,
      enabledSignalKeys: ['name-pattern'],
      namePatterns: ['^svc'],
      candidateThreshold: 1,
      excludedCanonicalUserIds: ['canonical-user-reference'],
    }
    const next = withServiceAccountDefaultReviewCadence(value, 'Quarterly')
    expect(next.enabledSignalKeys).toBe(value.enabledSignalKeys)
    expect(next.namePatterns).toBe(value.namePatterns)
    expect(next.excludedCanonicalUserIds).toBe(value.excludedCanonicalUserIds)
    expect(next.candidateThreshold).toBe(1)
  })

  it('requires explicit reset rather than silently repairing invalid configuration', () => {
    const value = { ...configured, allowedReviewCadenceKeys: ['Unknown'], candidateThreshold: 2 }
    expect(() => withServiceAccountAllowedReviewCadences(value, ['Monthly'])).toThrow()
    expect(resetServiceAccountReviewPolicy(value)).toEqual({
      ...value, allowedReviewCadenceKeys: [], defaultReviewCadenceKey: null,
    })
    expect(value.allowedReviewCadenceKeys).toEqual(['Unknown'])
  })

  it('summarizes configured, unconfigured, incomplete, and invalid policy honestly', () => {
    expect(serviceAccountReviewPolicySummary(configured)).toEqual([
      { label: 'Allowed review cadences', value: 'Monthly, Quarterly' },
      { label: 'Default review cadence', value: 'Monthly' },
    ])
    expect(serviceAccountReviewPolicySummary({})[1].value).toBe('Not configured')
    expect(serviceAccountReviewPolicySummary({
      allowedReviewCadenceKeys: ['Monthly'],
    })[1].value).toBe('Selection required')
    expect(serviceAccountReviewPolicySummary({
      allowedReviewCadenceKeys: ['Unknown'],
    })[1].value).toBe('Invalid policy')
  })

  it.each([
    null,
    42,
    [],
    { allowedReviewCadenceKeys: null },
    { allowedReviewCadenceKeys: 'Monthly' },
    { allowedReviewCadenceKeys: ['Unknown'] },
    { allowedReviewCadenceKeys: ['Monthly', 'Monthly'] },
    { defaultReviewCadenceKey: 42 },
    { allowedReviewCadenceKeys: [null] },
    { allowedReviewCadenceKeys: ['monthly'] },
  ])('fails closed on malformed policy %#', value => {
    expect(readServiceAccountReviewPolicy(value).status).toBe('invalid')
    expect(serviceAccountReviewPolicySaveError(value)).toBeTruthy()
  })
})
