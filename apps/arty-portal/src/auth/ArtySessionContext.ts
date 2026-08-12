import {
  createContext,
  useContext,
} from 'react'

import type {
  AccountInfo,
} from '@azure/msal-browser'

export type ArtyWorkspace = {
  targetOrganizationId: string
  targetOrganizationName: string
  targetOrganizationSlug: string
  actorOrganizationId: string | null
  actorOrganizationName: string | null
  role: string
  accessPath: string
  designation: string | null
  accessGrantId: string | null
}

export type ArtySecurityContext = {
  // Compatibility fields retained by the API.
  organizationId: string
  organizationName: string

  targetOrganizationId: string
  targetOrganizationName: string

  actorOrganizationId: string | null
  actorOrganizationName: string | null

  role: string
  accessPath: string
  designation: string | null
  accessGrantId: string | null

  token: string
  permissions: string[]
}

export type ArtyCurrentSecurityContext = {
  userId: string
  targetOrganizationId: string
  actorOrganizationId: string | null
  accessPath: string
  designation: string | null
  accessGrantId: string | null
  permissions: string[]
}
export type ArtySessionValue = {
  account: AccountInfo | null
  context: ArtySecurityContext | null
  workspaces: ArtyWorkspace[]
  workspaceSessionKey: string | null
  preferredWorkspaceKey: string | null
  initializing: boolean
  busy: boolean
  error: string | null

  signIn: () => Promise<void>

  selectWorkspace: (
    workspace: ArtyWorkspace,
  ) => Promise<void>

  chooseWorkspace: () => void

  signOut: () => Promise<void>
  clearError: () => void
}

export const ArtySessionContext =
  createContext<ArtySessionValue | undefined>(
    undefined,
  )

export function useArtySession() {
  const context =
    useContext(ArtySessionContext)

  if (!context) {
    throw new Error(
      'useArtySession must be used inside ArtySessionProvider.',
    )
  }

  return context
}
