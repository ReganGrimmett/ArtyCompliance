import type { TestMode } from '../../services/api/artimationRecipeTests'

export type RecipeDisplayNode = {
  id: string
  type: string
  actionType?: string
  target?: string
  label?: string
  name?: string
}

export function friendlyStepLabel(value: string) {
  return ({
    'browser.navigate': 'Open Destination',
    'browser.authenticate-microsoft': 'Interactive Sign-In',
    'browser.click': 'Click',
    'browser.fill': 'Enter Text',
    'browser.select-option': 'Select',
    'browser.wait': 'Wait For',
    'browser.find': 'Find',
    'browser.assert-text': 'Verify',
    'browser.conditional-access.open-setting': 'Conditional Access',
    'browser.page-zoom': 'Page Zoom',
    'browser.screenshot': 'Screenshot',
    'script.powershell': 'Run Approved Script',
    condition: 'Decision',
    switch: 'Choose by value',
    foreach: 'Repeat for each item',
    parallel: 'Parallel paths'
  } as Record<string, string>)[value] ?? 'Workflow step'
}

export function friendlyRecipeNodeLabel(node: RecipeDisplayNode) {
  const action = friendlyStepLabel(node.actionType ?? node.type)
  const description = [node.label, node.name, node.target]
    .find(value => typeof value === 'string' && value.trim().length > 0)
    ?.trim()
  return description ? `${action}: ${description}` : action
}

export function friendlyTestModeLabel(mode: TestMode) {
  return ({ Step: 'Test Step', Branch: 'Test Branch', From: 'Run From Here', Through: 'Run Through Here', Run: 'Test Run' } as Record<TestMode, string>)[mode]
}

export function friendlyServiceLabel(value: string) {
  const service = value.toLowerCase()
  if (service.includes('intune')) return 'Microsoft Intune'
  if (service.includes('graph') || service.includes('microsoft')) return 'Microsoft 365'
  if (service.startsWith('browser.') || service.includes('web')) return 'Web application'
  if (service.includes('windows') || service.includes('powershell')) return 'Windows environment'
  return 'Configured data source'
}

export function friendlyCloudLabel(value: string) {
  return ({
    commercial: 'Microsoft commercial cloud',
    gcc: 'Microsoft 365 GCC',
    gcchigh: 'Microsoft 365 GCC High',
    dod: 'Microsoft 365 DoD',
    usgov: 'Microsoft US Government cloud'
  } as Record<string, string>)[value.toLowerCase()] ?? 'Administrator-approved cloud'
}

export function friendlyRunnerLabel(value: string) {
  return ({ web: 'Secure browser', windows: 'Managed script' } as Record<string, string>)[value.toLowerCase()] ?? 'Managed collection'
}

export function friendlyScheduleStatus(value: string) {
  return ({
    active: 'Active',
    paused: 'Paused',
    retired: 'Retired'
  } as Record<string, string>)[value.toLowerCase()] ?? 'Status unavailable'
}

export function friendlyRunState(value: string) {
  return ({
    queued: 'Waiting to start',
    pending: 'Waiting',
    ready: 'Ready',
    running: 'In progress',
    waitingretry: 'Retry scheduled',
    waitingjoin: 'Waiting for another step',
    reviewpending: 'Review needed',
    succeeded: 'Completed',
    failed: 'Failed',
    cancelled: 'Cancelled',
    skipped: 'Skipped',
    timedout: 'Timed out'
  } as Record<string, string>)[value.toLowerCase()] ?? 'Status unavailable'
}
