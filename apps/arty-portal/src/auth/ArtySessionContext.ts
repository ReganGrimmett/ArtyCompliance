import {
  createContext,
  useContext,
} from 'react'

import type {
  AccountInfo,
} from '@azure/msal-browser'

export type ArtyOrganization = {
  id: string
  name: string
  slug: string
  role: string
}

export type ArtySecurityContext = {
  organizationId: string
  organizationName: string
  role: string
  token: string
  permissions: string[]
}

export type ArtySessionValue = {
  account: AccountInfo | null
  context: ArtySecurityContext | null
  organizations: ArtyOrganization[]
  initializing: boolean
  busy: boolean
  error: string | null
  signIn: () => Promise<void>
  selectOrganization: (
    organizationId: string,
  ) => Promise<void>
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
