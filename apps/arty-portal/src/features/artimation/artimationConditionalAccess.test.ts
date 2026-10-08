import { describe, expect, it } from 'vitest'
import { applyConditionalAccessInput, conditionalAccessInputVisible, conditionalAccessSummary } from './artimationConditionalAccess'
import type { ActionInput, GraphNode } from './artimationGraphModel'

const input = (name: string): ActionInput => ({
  name, valueType: 'string', required: false, maximumLength: 32, minimumInteger: null, maximumInteger: null,
})
const node = (values: Partial<GraphNode> = {}): GraphNode => ({
  id: 'ca', type: 'action', actionType: 'browser.conditional-access.open-setting', actionVersion: 2,
  policyName: 'Require MFA', section: 'Users', view: 'Exclude', ...values,
})

describe('guided Conditional Access authoring', () => {
  it('shows only fields required by the selected hierarchy', () => {
    expect(conditionalAccessInputVisible(node(), input('condition'))).toBe(false)
    expect(conditionalAccessInputVisible(node(), input('view'))).toBe(true)
    expect(conditionalAccessInputVisible(node({ section: 'Conditions', condition: 'Client apps' }), input('condition'))).toBe(true)
    expect(conditionalAccessInputVisible(node({ section: 'Conditions', condition: 'Client apps' }), input('view'))).toBe(false)
    expect(conditionalAccessInputVisible(node({ section: 'Conditions', condition: 'Locations' }), input('view'))).toBe(true)
  })

  it('clears incompatible child values and visibly defaults newly required views', () => {
    const grant = applyConditionalAccessInput(node({ condition: 'Locations' }), 'section', 'Grant')
    expect(grant).not.toHaveProperty('condition')
    expect(grant).not.toHaveProperty('view')

    const conditions = applyConditionalAccessInput(grant, 'section', 'Conditions')
    const locations = applyConditionalAccessInput(conditions, 'condition', 'Locations')
    expect(locations.view).toBe('Include')
    expect(locations.policyName).toBe('Require MFA')

    const clientApps = applyConditionalAccessInput({ ...locations, view: 'Exclude' }, 'condition', 'Client apps')
    expect(clientApps).not.toHaveProperty('view')
  })

  it('preserves an existing Exclude selection and summarizes human intent', () => {
    const users = applyConditionalAccessInput(node(), 'section', 'Target resources')
    expect(users.view).toBe('Exclude')
    expect(conditionalAccessSummary(users)).toBe('Require MFA → Target resources → Exclude')
  })
})
