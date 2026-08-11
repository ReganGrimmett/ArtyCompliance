import {
  useState,
  type ReactNode,
} from 'react'

import {
  InteractionRequiredAuthError,
  type AccountInfo,
} from '@azure/msal-browser'

import {
  useMsal,
} from '@azure/msal-react'

import {
  artyApiScope,
  loginRequest,
} from './msal'

import {
  ArtySessionContext,
  type ArtyOrganization,
  type ArtySecurityContext,
} from './ArtySessionContext'

function readStoredContext():
  ArtySecurityContext | null {
  const stored =
    sessionStorage.getItem(
      'arty.securityContext',
    )

  if (!stored) {
    return null
  }

  try {
    return JSON.parse(
      stored,
    ) as ArtySecurityContext
  } catch {
    sessionStorage.removeItem(
      'arty.securityContext',
    )

    return null
  }
}

export function ArtySessionProvider({
  children,
}: {
  children: ReactNode
}) {
  const { instance } = useMsal()

  const [account, setAccount] =
    useState<AccountInfo | null>(() =>
      instance.getActiveAccount()
      ?? instance.getAllAccounts()[0]
      ?? null,
    )

  const [context, setContext] =
    useState<ArtySecurityContext | null>(
      readStoredContext,
    )

  const [organizations, setOrganizations] =
    useState<ArtyOrganization[]>([])

  const [busy, setBusy] =
    useState(false)

  const [error, setError] =
    useState<string | null>(null)

  async function acquireApiToken(
    selectedAccount: AccountInfo,
  ) {
    try {
      return await instance.acquireTokenSilent({
        account: selectedAccount,
        scopes: [artyApiScope],
      })
    } catch (caught) {
      if (
        caught instanceof
        InteractionRequiredAuthError
      ) {
        return await instance.acquireTokenPopup({
          account: selectedAccount,
          scopes: [artyApiScope],
        })
      }

      throw caught
    }
  }

  async function loadOrganizations(
    accessToken: string,
  ) {
    const response = await fetch(
      '/api/auth/entra/organizations',
      {
        headers: {
          Authorization:
            `Bearer ${accessToken}`,
        },
      },
    )

    if (!response.ok) {
      throw new Error(
        `Unable to load Arty organizations (${response.status}).`,
      )
    }

    return (
      await response.json()
    ) as ArtyOrganization[]
  }

  async function establishContext(
    organizationId: string,
    accessToken: string,
  ) {
    const response = await fetch(
      '/api/auth/entra/context/organization',
      {
        method: 'POST',
        headers: {
          Authorization:
            `Bearer ${accessToken}`,
          'Content-Type':
            'application/json',
        },
        body: JSON.stringify({
          organizationId,
        }),
      },
    )

    if (!response.ok) {
      throw new Error(
        `Unable to establish organization context (${response.status}).`,
      )
    }

    const result = (
      await response.json()
    ) as ArtySecurityContext

    sessionStorage.setItem(
      'arty.securityContext',
      JSON.stringify(result),
    )

    setContext(result)
  }

  async function signIn() {
    setBusy(true)
    setError(null)

    try {
      let selectedAccount =
        account
        ?? instance.getActiveAccount()
        ?? instance.getAllAccounts()[0]
        ?? null

      if (!selectedAccount) {
        const login =
          await instance.loginPopup(
            loginRequest,
          )

        selectedAccount = login.account
      }

      if (!selectedAccount) {
        throw new Error(
          'Microsoft sign in did not return an account.',
        )
      }

      instance.setActiveAccount(
        selectedAccount,
      )

      setAccount(selectedAccount)

      const token =
        await acquireApiToken(
          selectedAccount,
        )

      const availableOrganizations =
        await loadOrganizations(
          token.accessToken,
        )

      setOrganizations(
        availableOrganizations,
      )

      if (
        availableOrganizations.length === 0
      ) {
        throw new Error(
          'Your Microsoft account is not assigned to an Arty organization.',
        )
      }

      if (
        availableOrganizations.length === 1
      ) {
        await establishContext(
          availableOrganizations[0].id,
          token.accessToken,
        )
      }
    } catch (caught) {
      setError(
        caught instanceof Error
          ? caught.message
          : 'Sign in failed.',
      )
    } finally {
      setBusy(false)
    }
  }

  async function selectOrganization(
    organizationId: string,
  ) {
    if (!account) {
      return
    }

    setBusy(true)
    setError(null)

    try {
      const token =
        await acquireApiToken(account)

      await establishContext(
        organizationId,
        token.accessToken,
      )
    } catch (caught) {
      setError(
        caught instanceof Error
          ? caught.message
          : 'Organization selection failed.',
      )
    } finally {
      setBusy(false)
    }
  }

  async function signOut() {
    sessionStorage.removeItem(
      'arty.securityContext',
    )

    setContext(null)
    setOrganizations([])

    await instance.logoutRedirect({
      account: account ?? undefined,
      postLogoutRedirectUri:
        `${window.location.origin}/login`,
    })
  }

  return (
    <ArtySessionContext.Provider
      value={{
        account,
        context,
        organizations,
        initializing: false,
        busy,
        error,
        signIn,
        selectOrganization,
        signOut,
        clearError: () =>
          setError(null),
      }}
    >
      {children}
    </ArtySessionContext.Provider>
  )
}
