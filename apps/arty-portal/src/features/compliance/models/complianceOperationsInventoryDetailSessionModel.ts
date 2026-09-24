/**
 * Keep an authorized detail subtree mounted during a refresh of that same
 * resource. Never carry a previous response across a scope or record change.
 * A completed failed refresh does not retain obsolete authorized content.
 */
export function retainComplianceInventoryDetail<T>(
  state: Readonly<{
    key: string
    resourceKey: string
    value: T
  }> | null,
  resourceKey: string | null,
  requestKey: string | null,
  completedKey: string | null,
): T | null {
  if (
    !state ||
    !resourceKey ||
    !requestKey ||
    state.resourceKey !== resourceKey
  ) {
    return null
  }

  if (
    state.key !== requestKey &&
    completedKey === requestKey
  ) {
    return null
  }

  return state.value
}
