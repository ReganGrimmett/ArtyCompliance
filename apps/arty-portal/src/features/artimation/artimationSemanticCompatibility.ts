import type { AuthoringAction, GraphNode } from './artimationGraphModel'

export type LegacyBrowserProjection = {
  action: AuthoringAction
  values: Record<string, unknown>
  needsReview: boolean
}

const technicalFields = new Set(['selector', 'frameSelector', 'contextSelectors', 'xpath', 'locator'])

export function projectLegacyBrowserStep(node: GraphNode, current: AuthoringAction | undefined, actions: AuthoringAction[]): LegacyBrowserProjection | null {
  if (!current || current.category !== 'Browser' || current.isPrimaryAuthoring !== false) return null
  const action = actions.find(candidate => candidate.actionType === current.actionType && candidate.isPrimaryAuthoring === true)
  if (!action) return null

  const values = defaults(action)
  let needsReview = false
  const selectorIntent = () => {
    const inferred = inferVisibleIntent(node.selector)
    if (!inferred) needsReview = true
    return inferred ?? ''
  }

  switch (node.actionType) {
    case 'browser.authenticate-microsoft':
      values.destination = 'https://entra.microsoft.com/'
      break
    case 'browser.navigate':
      values.destination = text(node.url) ?? text(node.destination) ?? ''
      needsReview = !values.destination
      break
    case 'browser.click':
      values.target = selectorIntent()
      break
    case 'browser.fill':
      values.field = selectorIntent()
      values.value = text(node.value) ?? ''
      values.replaceExisting = true
      needsReview ||= !values.value
      break
    case 'browser.wait':
      values.target = selectorIntent()
      break
    case 'browser.select-option':
      values.field = selectorIntent()
      values.option = text(node.value) ?? ''
      needsReview ||= !values.option
      break
    case 'browser.assert-text':
      values.text = text(node.text) ?? ''
      values.area = inferVisibleIntent(node.selector) ?? ''
      needsReview = !values.text
      break
    case 'browser.screenshot': {
      values.capture = evidenceName(node.fileName)
      const area = inferVisibleIntent(node.selector)
      values.captureMode = area ? 'Named area' : node.fullPage === true ? 'Full page' : 'Visible application window'
      values.area = area ?? ''
      needsReview = Boolean(node.selector) && !area
      break
    }
    default:
      return null
  }

  return { action, values, needsReview }
}

export function normalizeLegacyBrowserStep(
  node: GraphNode,
  current: AuthoringAction,
  projection: LegacyBrowserProjection,
  changedName: string,
  changedValue: unknown,
): GraphNode {
  const legacyActionFields = current.actionType === 'browser.screenshot' ? ['fullPage', 'fileName'] : []
  const obsolete = new Set([...technicalFields, ...legacyActionFields, ...current.inputs.map(input => input.name), 'actionType', 'actionVersion'])
  const normalized: GraphNode = { id: node.id, type: node.type }
  for (const [name, value] of Object.entries(node))
    if (name !== 'id' && name !== 'type' && !obsolete.has(name)) normalized[name] = value

  normalized.actionType = projection.action.actionType
  normalized.actionVersion = projection.action.version
  for (const input of projection.action.inputs) {
    const value = input.name === changedName ? changedValue : projection.values[input.name]
    if (value !== undefined && value !== null && value !== '') normalized[input.name] = value
  }
  if (changedName === 'failureBehavior' || changedName === 'timeoutSeconds') {
    if (changedValue !== undefined && changedValue !== null && changedValue !== '') normalized[changedName] = changedValue
    else delete normalized[changedName]
  }
  return normalized
}

function defaults(action: AuthoringAction) {
  const values: Record<string, unknown> = {}
  for (const input of action.inputs) {
    if (input.defaultValue === null || input.defaultValue === undefined) continue
    values[input.name] = input.valueType === 'boolean' ? input.defaultValue === 'true'
      : input.valueType === 'integer' ? Number(input.defaultValue) : input.defaultValue
  }
  return values
}

function text(value: unknown) {
  return typeof value === 'string' && value.trim() ? value.trim() : null
}

function evidenceName(value: unknown) {
  const name = text(value)
  return name ? name.replace(/\.[a-z0-9]{1,8}$/i, '') : ''
}

function inferVisibleIntent(value: unknown) {
  const source = text(value)
  if (!source) return null
  const patterns = [
    /^text\s*=\s*["']?(.+?)["']?$/i,
    /^(?:button|a|label|span)?\s*:has-text\(["'](.+?)["']\)$/i,
    /^(?:button|a|label|span)?\s*:text-is\(["'](.+?)["']\)$/i,
    /^role=[a-z-]+\[name=["'](.+?)["']\]$/i,
    /^\[(?:aria-label|title|name)=["'](.+?)["']\]$/i,
    /^getBy(?:Role|Text|Label)\([^,]+,?\s*["'](.+?)["']\)$/i,
  ]
  for (const pattern of patterns) {
    const match = source.match(pattern)
    if (match?.[1]?.trim()) return match[1].trim()
  }
  if (!/[#.[\]>:+*=]/.test(source) && !/^(?:body|html|main|section|div|span|button|a)$/i.test(source)) return source
  return null
}
