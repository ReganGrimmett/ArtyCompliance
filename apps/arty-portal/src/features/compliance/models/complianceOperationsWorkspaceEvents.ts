export const complianceWorkspaceRefreshEvent = 'arty:compliance-operations:refresh'

export function requestComplianceWorkspaceRefresh(targetKind: string, targetId: string): void {
  window.dispatchEvent(new CustomEvent(complianceWorkspaceRefreshEvent, {
    detail: { targetKind, targetId },
  }))
}

/** Events request a read, never authorize an operation or trigger source synchronization. */
export function matchesComplianceRefreshEvent(event: Event, targetKind: string, targetId: string): boolean {
  if (!(event instanceof CustomEvent)) return false
  const detail: unknown = event.detail
  return typeof detail === 'object' && detail !== null &&
    'targetKind' in detail && detail.targetKind === targetKind &&
    'targetId' in detail && typeof detail.targetId === 'string' &&
    detail.targetId.toLowerCase() === targetId.toLowerCase()
}
