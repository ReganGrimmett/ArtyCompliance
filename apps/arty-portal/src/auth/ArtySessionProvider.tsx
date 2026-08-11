import {
  useEffect,
  useRef,
  useState,
  type ReactNode,
} from 'react'

import {
  InteractionRequiredAuthError,
  InteractionStatus,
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

const securityContextKey =
  'arty.securityContext'

const securityContextAccountKey =
  'arty.securityContext.account'

const pendingOrganizationKey =
  'arty.pendingOrganizationId'

function clearStoredSecurityContext() {
  sessionStorage.removeItem(
    securityContextKey,
  )

  sessionStorage.removeItem(
    securityContextAccountKey,
  )
}

function readStoredContext(
  account: AccountInfo | null,
): ArtySecurityContext | null {
  const stored =
    sessionStorage.getItem(
      securityContextKey,
    )

  if (!stored || !account) {
    return null
  }

  const storedAccountId =
    sessionStorage.getItem(
      securityContextAccountKey,
    )

  /*
   * Contexts created before account binding
   * are intentionally discarded once.
   */
  if (
    !storedAccountId ||
    storedAccountId !==
      account.homeAccountId
  ) {
    clearStoredSecurityContext()
    return null
  }

  try {
    return JSON.parse(
      stored,
    ) as ArtySecurityContext
  } catch {
    clearStoredSecurityContext()
    return null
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

async function requestSecurityContext(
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

  return (
    await response.json()
  ) as ArtySecurityContext
}

function storeSecurityContext(
  context: ArtySecurityContext,
  account: AccountInfo,
) {
  sessionStorage.setItem(
    securityContextKey,
    JSON.stringify(context),
  )

  sessionStorage.setItem(
    securityContextAccountKey,
    account.homeAccountId,
  )
}

export function ArtySessionProvider({
  children,
}: {
  children: ReactNode
}) {
  const {
    instance,
    accounts,
    inProgress,
  } = useMsal()

  /*
   * Never arbitrarily use accounts[0]
   * when multiple Microsoft identities
   * exist in the MSAL cache.
   */
  const account =
    instance.getActiveAccount()
    ?? (
      accounts.length === 1
        ? accounts[0]
        : null
    )

  const [context, setContext] =
    useState<ArtySecurityContext | null>(
      () =>
        readStoredContext(
          instance.getActiveAccount()
          ?? (
            instance
              .getAllAccounts()
              .length === 1
              ? instance
                  .getAllAccounts()[0]
              : null
          ),
        ),
    )

  const [organizations, setOrganizations] =
    useState<ArtyOrganization[]>([])

  const [busy, setBusy] =
    useState(false)

  const [error, setError] =
    useState<string | null>(null)

  const automaticBootstrap =
    useRef<Promise<void> | null>(null)

  const contextMatchesAccount =
    !context ||
    (
      account !== null &&
      sessionStorage.getItem(
        securityContextAccountKey,
      ) === account.homeAccountId
    )

  const activeContext =
    contextMatchesAccount
      ? context
      : null

  const activeOrganizations =
    contextMatchesAccount
      ? organizations
      : []

  useEffect(() => {
    if (
      context &&
      !contextMatchesAccount
    ) {
      clearStoredSecurityContext()
    }
  }, [
    context,
    contextMatchesAccount,
  ])

  useEffect(() => {
    if (
      inProgress !== InteractionStatus.None ||
      !account ||
      activeContext ||
      activeOrganizations.length > 0 ||
      error ||
      busy ||
      automaticBootstrap.current
    ) {
      return
    }

    const bootstrap = async () => {
      try {
        let tokenResult

        try {
          tokenResult =
            await instance.acquireTokenSilent({
              account,
              scopes: [artyApiScope],
            })
        } catch (caught) {
          if (
            caught instanceof
            InteractionRequiredAuthError
          ) {
            setError(
              'Your Microsoft session needs to be refreshed. Select Continue with Microsoft to finish signing in.',
            )

            return
          }

          throw caught
        }

        const availableOrganizations =
          await loadOrganizations(
            tokenResult.accessToken,
          )

        if (
          availableOrganizations.length === 0
        ) {
          setOrganizations([])

          setError(
            'Your Microsoft account is not assigned to an Arty organization.',
          )

          return
        }

        const pendingOrganizationId =
          sessionStorage.getItem(
            pendingOrganizationKey,
          )

        const pendingOrganization =
          pendingOrganizationId
            ? availableOrganizations.find(
                organization =>
                  organization.id ===
                  pendingOrganizationId,
              )
            : undefined

        const automaticOrganization =
          pendingOrganization
          ?? (
            availableOrganizations.length === 1
              ? availableOrganizations[0]
              : null
          )

        if (automaticOrganization) {
          const securityContext =
            await requestSecurityContext(
              automaticOrganization.id,
              tokenResult.accessToken,
            )

          storeSecurityContext(
            securityContext,
            account,
          )

          sessionStorage.removeItem(
            pendingOrganizationKey,
          )

          setContext(
            securityContext,
          )
        }

        setOrganizations(
          availableOrganizations,
        )

        setError(null)
      } catch (caught) {
        setError(
          caught instanceof Error
            ? caught.message
            : 'Authentication initialization failed.',
        )
      }
    }

    const operation = bootstrap()

    automaticBootstrap.current =
      operation

    void operation.finally(() => {
      if (
        automaticBootstrap.current ===
        operation
      ) {
        automaticBootstrap.current = null
      }
    })
  }, [
    account,
    busy,
    activeContext,
    activeOrganizations.length,
    error,
    inProgress,
    instance,
  ])

  async function signIn() {
    setBusy(true)
    setError(null)

    clearStoredSecurityContext()

    sessionStorage.removeItem(
      pendingOrganizationKey,
    )

    setContext(null)
    setOrganizations([])

    try {
      await instance.loginRedirect({
        ...loginRequest,
        redirectStartPage:
          `${window.location.origin}/login`,
      })
    } catch (caught) {
      setError(
        caught instanceof Error
          ? caught.message
          : 'Sign in failed.',
      )

      setBusy(false)
    }
  }

  async function selectOrganization(
    organizationId: string,
  ) {
    if (
      !account ||
      inProgress !== InteractionStatus.None
    ) {
      return
    }

    setBusy(true)
    setError(null)

    sessionStorage.setItem(
      pendingOrganizationKey,
      organizationId,
    )

    try {
      let tokenResult

      try {
        tokenResult =
          await instance.acquireTokenSilent({
            account,
            scopes: [artyApiScope],
          })
      } catch (caught) {
        if (
          caught instanceof
          InteractionRequiredAuthError
        ) {
          await instance.acquireTokenRedirect({
            account,
            scopes: [artyApiScope],
            redirectStartPage:
              `${window.location.origin}/login`,
          })

          return
        }

        throw caught
      }

      const securityContext =
        await requestSecurityContext(
          organizationId,
          tokenResult.accessToken,
        )

      storeSecurityContext(
        securityContext,
        account,
      )

      sessionStorage.removeItem(
        pendingOrganizationKey,
      )

      setContext(
        securityContext,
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
    clearStoredSecurityContext()

    sessionStorage.removeItem(
      pendingOrganizationKey,
    )

    setContext(null)
    setOrganizations([])

    await instance.logoutRedirect({
      account: account ?? undefined,
      postLogoutRedirectUri:
        `${window.location.origin}/login`,
    })
  }

  const initializing =
    inProgress !== InteractionStatus.None ||
    Boolean(
      account &&
      !activeContext &&
      activeOrganizations.length === 0 &&
      !error,
    )

  return (
    <ArtySessionContext.Provider
      value={{
        account,
        context: activeContext,
        organizations: activeOrganizations,
        initializing,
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
