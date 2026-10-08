import type { ActionInput, GraphNode } from './artimationGraphModel'

export const conditionalAccessActionType = 'browser.conditional-access.open-setting'
export const conditionalAccessGuidedVersion = 2

const sectionViews = new Set(['Users', 'Target resources', 'Network'])
const conditionViews = new Set(['Device platforms', 'Locations'])

export function isGuidedConditionalAccess(node: GraphNode | undefined) {
  return node?.actionType === conditionalAccessActionType && node.actionVersion === conditionalAccessGuidedVersion
}

export function conditionalAccessInputVisible(node: GraphNode, input: ActionInput) {
  if (!isGuidedConditionalAccess(node)) return true
  if (input.name === 'condition') return node.section === 'Conditions'
  if (input.name === 'view') return sectionViews.has(String(node.section ?? '')) ||
    node.section === 'Conditions' && conditionViews.has(String(node.condition ?? ''))
  return true
}

export function applyConditionalAccessInput(node: GraphNode, name: string, value: unknown): GraphNode {
  const next = { ...node, [name]: value }
  if (!isGuidedConditionalAccess(next)) return next

  if (name === 'section') {
    if (value !== 'Conditions') delete next.condition
    if (!sectionViews.has(String(value ?? ''))) delete next.view
  }
  if (name === 'condition' && !conditionViews.has(String(value ?? ''))) delete next.view

  const needsView = sectionViews.has(String(next.section ?? '')) ||
    next.section === 'Conditions' && conditionViews.has(String(next.condition ?? ''))
  if (needsView && typeof next.view !== 'string') next.view = 'Include'
  return next
}

export function conditionalAccessSummary(node: GraphNode) {
  if (!isGuidedConditionalAccess(node)) return null
  const path = [node.policyName, node.section, node.condition, node.view]
    .filter(value => typeof value === 'string' && value.trim().length > 0)
  return path.length ? path.join(' → ') : 'Choose the policy and section to inspect.'
}
