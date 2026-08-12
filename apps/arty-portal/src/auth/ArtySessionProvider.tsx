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
  type ArtyCurrentSecurityContext,
  type ArtySecurityContext,
  type ArtyWorkspace,
} from './ArtySessionContext'

import {
  orderWorkspacesByPreference,
  readPreferredWorkspaceKey,
  rememberWorkspace,
  workspaceKey,
} from './workspacePreferences'
import {
  setApiSecurityToken,
} from '../services/api/client'

const securityContextKey =
  'arty.securityContext'

const securityContextAccountKey =
  'arty.securityContext.account'

const securityContextVersionKey =
  'arty.securityContext.version'

const currentSecurityContextVersion =
  '4'

const pendingWorkspaceKey =
  'arty.pendingWorkspace'

const forceWorkspaceChoiceKey =
  'arty.forceWorkspaceChoice'
const legacyPendingOrganizationKey =
  'arty.pendingOrganizationId'

function clearStoredSecurityContext() {
  sessionStorage.removeItem(
    securityContextKey,
  )

  sessionStorage.removeItem(
    securityContextAccountKey,
  )

  sessionStorage.removeItem(
    securityContextVersionKey,
  )

  setApiSecurityToken(null)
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

  const storedVersion =
    sessionStorage.getItem(
      securityContextVersionKey,
    )

  if (
    storedVersion !==
    currentSecurityContextVersion
  ) {
    clearStoredSecurityContext()
    return null
  }

  const storedAccountId =
    sessionStorage.getItem(
      securityContextAccountKey,
    )

  if (
    !storedAccountId ||
    storedAccountId !==
      account.homeAccountId
  ) {
    clearStoredSecurityContext()
    return null
  }

  try {
    const parsed =
      JSON.parse(
        stored,
      ) as ArtySecurityContext

    if (
      !parsed.targetOrganizationId ||
      !parsed.targetOrganizationName ||
      !parsed.accessPath ||
      !Array.isArray(
        parsed.permissions,
      ) ||
      !parsed.permissions.every(
        permission =>
          typeof permission ===
            'string' &&
          permission.length > 0,
      )
    ) {
      clearStoredSecurityContext()
      return null
    }

    return parsed
  } catch {
    clearStoredSecurityContext()
    return null
  }
}

async function loadWorkspaces(
  accessToken: string,
) {
  const response =
    await fetch(
      '/api/auth/entra/workspaces',
      {
        headers: {
          Authorization:
            `Bearer ${accessToken}`,
        },
      },
    )

  if (!response.ok) {
    throw new Error(
      `Unable to load Arty workspaces (${response.status}).`,
    )
  }

  return (
    await response.json()
  ) as ArtyWorkspace[]
}

async function requestSecurityContext(
  workspace: ArtyWorkspace,
  accessToken: string,
) {
  const response =
    await fetch(
      '/api/auth/entra/context/workspace',
      {
        method: 'POST',

        headers: {
          Authorization:
            `Bearer ${accessToken}`,

          'Content-Type':
            'application/json',
        },

        body: JSON.stringify({
          targetOrganizationId:
            workspace.targetOrganizationId,

          accessPath:
            workspace.accessPath,

          accessGrantId:
            workspace.accessGrantId,
        }),
      },
    )

  if (!response.ok) {
    throw new Error(
      `Unable to establish workspace context (${response.status}).`,
    )
  }

  return (
    await response.json()
  ) as ArtySecurityContext
}

async function requestCurrentSecurityContext(
  context: ArtySecurityContext,
): Promise<ArtyCurrentSecurityContext | null> {
  const response =
    await fetch(
      '/api/auth/context/current',
      {
        headers: {
          Authorization:
            `Bearer ${context.token}`,
        },
      },
    )

  if (
    response.status === 401 ||
    response.status === 403
  ) {
    return null
  }

  if (!response.ok) {
    throw new Error(
      `Unable to validate the active Arty workspace (${response.status}).`,
    )
  }

  return (
    await response.json()
  ) as ArtyCurrentSecurityContext
}

function currentContextMatchesStored(
  stored: ArtySecurityContext,
  current: ArtyCurrentSecurityContext,
) {
  return (
    stored.targetOrganizationId ===
      current.targetOrganizationId &&
    stored.actorOrganizationId ===
      current.actorOrganizationId &&
    stored.accessPath ===
      current.accessPath &&
    stored.designation ===
      current.designation &&
    stored.accessGrantId ===
      current.accessGrantId
  )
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

  sessionStorage.setItem(
    securityContextVersionKey,
    currentSecurityContextVersion,
  )

  setApiSecurityToken(
    context.token,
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
   * Never arbitrarily select accounts[0]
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

  const [contextValidated, setContextValidated] =
    useState(false)

  const [workspaces, setWorkspaces] =
    useState<ArtyWorkspace[]>([])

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
    contextMatchesAccount &&
    contextValidated
      ? context
      : null

  const activeWorkspaces =
    contextMatchesAccount
      ? workspaces
      : []

  const workspaceSessionKey =
    activeContext
      ? workspaceKey(activeContext)
      : null

  const preferredWorkspaceKey =
    account
      ? readPreferredWorkspaceKey(
          account.homeAccountId,
        )
      : null

  const storedContextPendingValidation =
    Boolean(
      account &&
      context &&
      contextMatchesAccount &&
      !contextValidated,
    )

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
      !context ||
      !contextMatchesAccount ||
      contextValidated
    ) {
      return
    }

    let cancelled = false

    const validateStoredContext = async () => {
      try {
        const current =
          await requestCurrentSecurityContext(
            context,
          )

        if (cancelled) {
          return
        }

        if (
          !current ||
          !currentContextMatchesStored(
            context,
            current,
          )
        ) {
          clearStoredSecurityContext()

          setContext(null)
          setContextValidated(false)
          setWorkspaces([])

          return
        }

        const refreshedContext = {
          ...context,
          permissions:
            current.permissions,
        }

        storeSecurityContext(
          refreshedContext,
          account,
        )

        setContext(
          refreshedContext,
        )
        setContextValidated(true)
      } catch (caught) {
        if (cancelled) {
          return
        }

        setError(
          caught instanceof Error
            ? caught.message
            : 'Workspace validation failed.',
        )
      }
    }

    void validateStoredContext()

    return () => {
      cancelled = true
    }
  }, [
    account,
    context,
    contextMatchesAccount,
    contextValidated,
    inProgress,
  ])
  useEffect(() => {
    if (
      inProgress !== InteractionStatus.None ||
      !account ||
      storedContextPendingValidation ||
      activeContext ||
      activeWorkspaces.length > 0 ||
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

        const discoveredWorkspaces =
          await loadWorkspaces(
            tokenResult.accessToken,
          )

        const availableWorkspaces =
          orderWorkspacesByPreference(
            account.homeAccountId,
            discoveredWorkspaces,
          )

        if (
          availableWorkspaces.length === 0
        ) {
          setWorkspaces([])

          setError(
            'Your Microsoft account does not currently have access to an Arty workspace.',
          )

          return
        }

        const pendingKey =
          sessionStorage.getItem(
            pendingWorkspaceKey,
          )

        const pendingWorkspace =
          pendingKey
            ? availableWorkspaces.find(
                workspace =>
                  workspaceKey(
                    workspace,
                  ) === pendingKey,
              )
            : undefined

        const forceWorkspaceChoice =
          sessionStorage.getItem(
            forceWorkspaceChoiceKey,
          ) === '1'

        const preferredKey =
          readPreferredWorkspaceKey(
            account.homeAccountId,
          )

        const preferredWorkspace =
          !forceWorkspaceChoice &&
          preferredKey
            ? availableWorkspaces.find(
                workspace =>
                  workspaceKey(
                    workspace,
                  ) === preferredKey,
              )
            : undefined

        const automaticWorkspace =
          pendingWorkspace
          ?? preferredWorkspace
          ?? (
            !forceWorkspaceChoice &&
            availableWorkspaces.length === 1
              ? availableWorkspaces[0]
              : null
          )

        if (automaticWorkspace) {
          const securityContext =
            await requestSecurityContext(
              automaticWorkspace,
              tokenResult.accessToken,
            )

          storeSecurityContext(
            securityContext,
            account,
          )

          rememberWorkspace(
            account.homeAccountId,
            automaticWorkspace,
          )

          sessionStorage.removeItem(
            pendingWorkspaceKey,
          )

          sessionStorage.removeItem(
            forceWorkspaceChoiceKey,
          )

          sessionStorage.removeItem(
            legacyPendingOrganizationKey,
          )

          setContext(
            securityContext,
          )
          setContextValidated(true)
        }

        setWorkspaces(
          availableWorkspaces,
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

    const operation =
      bootstrap()

    automaticBootstrap.current =
      operation

    void operation.finally(() => {
      if (
        automaticBootstrap.current ===
        operation
      ) {
        automaticBootstrap.current =
          null
      }
    })
  }, [
    account,
    busy,
    activeContext,
    activeWorkspaces.length,
    storedContextPendingValidation,
    error,
    inProgress,
    instance,
  ])

  async function signIn() {
    setBusy(true)
    setError(null)

    clearStoredSecurityContext()

    sessionStorage.removeItem(
      pendingWorkspaceKey,
    )

    sessionStorage.removeItem(
      forceWorkspaceChoiceKey,
    )

    sessionStorage.removeItem(
      legacyPendingOrganizationKey,
    )

    setContext(null)
    setContextValidated(false)
    setWorkspaces([])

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

  async function selectWorkspace(
    workspace: ArtyWorkspace,
  ) {
    if (
      !account ||
      inProgress !== InteractionStatus.None
    ) {
      return
    }

    setBusy(true)
    setError(null)

    /*
     * Fail closed during a workspace
     * transition. The previous Arty token
     * must not remain usable while the new
     * context is being established.
     */
    clearStoredSecurityContext()

    setContext(null)
    setContextValidated(false)

    sessionStorage.setItem(
      pendingWorkspaceKey,
      workspaceKey(
        workspace,
      ),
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
          workspace,
          tokenResult.accessToken,
        )

      storeSecurityContext(
        securityContext,
        account,
      )

      rememberWorkspace(
        account.homeAccountId,
        workspace,
      )

      sessionStorage.removeItem(
        pendingWorkspaceKey,
      )

      sessionStorage.removeItem(
        forceWorkspaceChoiceKey,
      )

      sessionStorage.removeItem(
        legacyPendingOrganizationKey,
      )

      setContext(
        securityContext,
      )
      setContextValidated(true)
    } catch (caught) {
      setError(
        caught instanceof Error
          ? caught.message
          : 'Workspace selection failed.',
      )
    } finally {
      setBusy(false)
    }
  }

  function chooseWorkspace() {
    sessionStorage.setItem(
      forceWorkspaceChoiceKey,
      '1',
    )

    clearStoredSecurityContext()

    sessionStorage.removeItem(
      pendingWorkspaceKey,
    )

    sessionStorage.removeItem(
      legacyPendingOrganizationKey,
    )

    /*
     * Force a fresh discovery rather than
     * trusting the previously loaded list.
     * Revoked or newly granted access is
     * therefore reflected when switching.
     */
    setContext(null)
    setContextValidated(false)
    setWorkspaces([])
    setError(null)
  }

  async function signOut() {
    clearStoredSecurityContext()

    sessionStorage.removeItem(
      pendingWorkspaceKey,
    )

    sessionStorage.removeItem(
      forceWorkspaceChoiceKey,
    )

    sessionStorage.removeItem(
      legacyPendingOrganizationKey,
    )

    setContext(null)
    setContextValidated(false)
    setWorkspaces([])

    await instance.logoutRedirect({
      account:
        account ?? undefined,

      postLogoutRedirectUri:
        `${window.location.origin}/login`,
    })
  }

  const initializing =
    inProgress !== InteractionStatus.None ||
    Boolean(
      account &&
      !activeContext &&
      activeWorkspaces.length === 0 &&
      !error,
    )

  return (
    <ArtySessionContext.Provider
      value={{
        account,
        context: activeContext,
        workspaces: activeWorkspaces,
        workspaceSessionKey,
        preferredWorkspaceKey,
        initializing,
        busy,
        error,
        signIn,
        selectWorkspace,
        chooseWorkspace,
        signOut,
        clearError: () =>
          setError(null),
      }}
    >
      {children}
    </ArtySessionContext.Provider>
  )
}
