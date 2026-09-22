import { lazy, type ComponentType, type LazyExoticComponent } from 'react'
import type { ArtySecurityContext } from '../../auth/ArtySessionContext'
import { getComplianceOperationsAccess } from '../../services/api/complianceOperationsAccess'
import {
  canComplianceOperation, complianceScopeKey,
} from '../compliance/security/complianceOperationsAccess'
import { complianceOperationsRequestScope } from '../compliance/security/complianceOperationsSessionScope'
import { complianceSettingsSectionDefinitions } from '../compliance/models/complianceOperationsSettingsWorkspaceModel'

export type WorkspaceSettingsSession = Readonly<{
  context: ArtySecurityContext | null
  sessionKey: string | null
}>

export type WorkspaceSettingsSectionAccess = Readonly<{
  key: string
  label: string
  description: string
  group: string
  viewPermission: string
  managePermission: string
  canManage: boolean
}>

export type WorkspaceSettingsAccess = Readonly<{
  key: string
  targetKind: string
  targetId: string
  targetName: string
  sections: readonly WorkspaceSettingsSectionAccess[]
}>

export type WorkspaceSettingsRegistration = Readonly<{
  key: string
  title: string
  description: string
  canonicalPath: string
  component: LazyExoticComponent<ComponentType>
  resolveAccess: (
    readSession: () => WorkspaceSettingsSession,
    signal: AbortSignal,
  ) => Promise<WorkspaceSettingsAccess | null>
}>

/** Scope identity for presentation caches, not a replacement authorization policy. */
export function workspaceSettingsSessionIdentity(session: WorkspaceSettingsSession): string | null {
  const { context, sessionKey } = session
  if (!context || !sessionKey) return null
  return JSON.stringify([
    sessionKey, context.targetOrganizationId, context.actorOrganizationId,
    context.accessPath, context.designation, context.accessGrantId,
    [...context.permissions].sort(),
  ])
}

export function registerWorkspaceSettings(
  registrations: readonly WorkspaceSettingsRegistration[],
): readonly WorkspaceSettingsRegistration[] {
  const keys = new Set<string>()
  const paths = new Set<string>()
  for (const registration of registrations) {
    if (!/^[a-z][a-z0-9-]*$/.test(registration.key) ||
      !/^\/[a-z0-9/-]+$/.test(registration.canonicalPath) ||
      registration.canonicalPath.startsWith('//') ||
      keys.has(registration.key) || paths.has(registration.canonicalPath)) {
      throw new Error('Workspace settings registrations require unique keys and local canonical routes.')
    }
    keys.add(registration.key)
    paths.add(registration.canonicalPath)
  }
  return Object.freeze(registrations.map(registration => Object.freeze({ ...registration })))
}

async function resolveComplianceSettings(
  readSession: () => WorkspaceSettingsSession,
  signal: AbortSignal,
): Promise<WorkspaceSettingsAccess | null> {
  const issued = readSession()
  const issuedIdentity = workspaceSettingsSessionIdentity(issued)
  const scope = complianceOperationsRequestScope(issued.context, issued.sessionKey)
  if (!issuedIdentity || !scope || !complianceScopeKey(scope) || signal.aborted) return null

  // Local permissions are a no-request prefilter. Server capabilities remain authoritative.
  if (!complianceSettingsSectionDefinitions.some(section =>
    scope.permissions.includes(section.viewPermission))) return null

  const readScope = () => {
    const session = readSession()
    return complianceOperationsRequestScope(session.context, session.sessionKey)
  }
  const access = await getComplianceOperationsAccess(readScope, signal)
  const current = readSession()
  const currentScope = readScope()
  if (signal.aborted || issuedIdentity !== workspaceSettingsSessionIdentity(current) || !currentScope)
    return null

  const sections = complianceSettingsSectionDefinitions
    .filter(section => canComplianceOperation(access, currentScope, section.viewPermission))
    .map(section => ({
      ...section,
      canManage: canComplianceOperation(access, currentScope, section.managePermission),
    }))

  return sections.length === 0 ? null : {
    key: 'compliance-operations',
    targetKind: access.target.kind,
    targetId: access.target.id,
    targetName: access.targetName,
    sections,
  }
}

export const workspaceSettingsRegistrations = registerWorkspaceSettings([
  {
    key: 'compliance-operations',
    title: 'Compliance Operations',
    description: 'Review ownership, review schedules, alerts, inventory policies, and data sources.',
    canonicalPath: '/compliance/settings',
    component: lazy(() => import('../compliance/components/workspace/ComplianceOperationsSettingsWorkspacePage')),
    resolveAccess: resolveComplianceSettings,
  },
])

export function workspaceSettingsRegistration(key: string) {
  return workspaceSettingsRegistrations.find(registration => registration.key === key) ?? null
}

export function centralWorkspaceSettingsPath(key: string, section?: string) {
  if (!workspaceSettingsRegistration(key)) throw new Error('Unknown workspace settings registration.')
  const path = `/settings/workspaces/${encodeURIComponent(key)}`
  return section ? `${path}?${new URLSearchParams({ section }).toString()}` : path
}
