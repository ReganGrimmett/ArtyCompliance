import { createContext, useContext } from 'react'
import type { ComplianceAccess, ComplianceRequestScope } from '../security/complianceOperationsAccess'
import type { ComplianceReadScope } from '../hooks/useComplianceOperationsRead'

export type ComplianceWorkspaceRuntime = Readonly<{
  scope: ComplianceRequestScope | null
  stamp: string | null
  readScope: ComplianceReadScope
  access: ComplianceAccess | null
  loading: boolean
  error: string | null
  refreshVersion: number
  refresh: () => void
}>
export const ComplianceOperationsWorkspaceContext = createContext<ComplianceWorkspaceRuntime | null>(null)

export function useComplianceWorkspace(): ComplianceWorkspaceRuntime {
  const value = useContext(ComplianceOperationsWorkspaceContext)
  if (!value) throw new Error('Compliance Operations requires its session-bound workspace provider.')
  return value
}
