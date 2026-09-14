import { apiClient } from './client'
import {
  complianceScopeKey,
  resolveComplianceAccess,
  type ComplianceAccess,
  type ComplianceRequestScope,
} from '../../features/compliance/security/complianceOperationsAccess'

/** readScope must return the current session, not the captured session at mount time.
 * Aborted, switched, or denied contexts never publish a retained access snapshot. */
export async function getComplianceOperationsAccess(
  readScope: () => ComplianceRequestScope | null,
  signal?: AbortSignal,
): Promise<ComplianceAccess> {
  const current = readScope()
  if (!current || !complianceScopeKey(current) || signal?.aborted)
    throw new Error('An authorized Compliance Operations target is required.')
  const issued: ComplianceRequestScope = {
    ...current, target: { ...current.target }, permissions: [...current.permissions],
  }

  const response = await apiClient.get<unknown>(
    `/api/compliance-operations/targets/${encodeURIComponent(issued.target.kind)}/${encodeURIComponent(issued.target.id)}/access`,
    { signal },
  )
  const live = readScope()
  const access = live && !signal?.aborted
    ? resolveComplianceAccess(response.data, issued, live) : null
  if (!access) throw new Error('Compliance Operations access changed or was not resolved.')
  return access
}
