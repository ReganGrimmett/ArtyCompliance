import { useState } from 'react'
import {
  Alert,
  Box,
  Button,
  CircularProgress,
  Paper,
  Stack,
  Typography,
} from '@mui/material'
import {
  InteractionRequiredAuthError,
} from '@azure/msal-browser'
import { useMsal } from '@azure/msal-react'

import {
  artyApiScope,
  loginRequest,
} from '../../auth/msal'

import type {
  ArtyWorkspace,
} from '../../auth/ArtySessionContext'

type TokenClaims = {
  tid?: string
  oid?: string
  sub?: string
  aud?: string
  scp?: string
  iss?: string
}

function decodeJwtPayload(
  token: string,
): TokenClaims {
  const parts =
    token.split('.')

  if (parts.length !== 3) {
    throw new Error(
      'The API access token is not a JWT.',
    )
  }

  const base64Url =
    parts[1]

  const base64 =
    base64Url
      .replace(/-/g, '+')
      .replace(/_/g, '/')

  const padded =
    base64.padEnd(
      Math.ceil(
        base64.length / 4,
      ) * 4,
      '=',
    )

  const json =
    decodeURIComponent(
      Array.from(
        atob(padded),
      )
        .map(
          character =>
            `%${character
              .charCodeAt(0)
              .toString(16)
              .padStart(2, '0')}`,
        )
        .join(''),
    )

  return JSON.parse(
    json,
  ) as TokenClaims
}

export default function AuthTestPage() {
  const { instance } =
    useMsal()

  const [claims, setClaims] =
    useState<TokenClaims | null>(null)

  const [
    contextResult,
    setContextResult,
  ] = useState<string | null>(null)

  const [
    protectedResult,
    setProtectedResult,
  ] = useState<string | null>(null)

  const [
    selectedWorkspace,
    setSelectedWorkspace,
  ] = useState<ArtyWorkspace | null>(
    null,
  )

  const [error, setError] =
    useState<string | null>(null)

  const [loading, setLoading] =
    useState(false)

  async function authenticate() {
    setLoading(true)
    setError(null)
    setClaims(null)
    setContextResult(null)
    setProtectedResult(null)
    setSelectedWorkspace(null)

    try {
      const allAccounts =
        instance.getAllAccounts()

      const account =
        instance.getActiveAccount()
        ?? (
          allAccounts.length === 1
            ? allAccounts[0]
            : null
        )

      if (!account) {
        await instance.loginRedirect({
          ...loginRequest,

          redirectStartPage:
            `${window.location.origin}/auth-test`,
        })

        return
      }

      let tokenResult

      try {
        tokenResult =
          await instance.acquireTokenSilent({
            account,
            scopes: [artyApiScope],
          })
      } catch (tokenError) {
        if (
          tokenError instanceof
          InteractionRequiredAuthError
        ) {
          await instance.acquireTokenRedirect({
            account,
            scopes: [artyApiScope],

            redirectStartPage:
              `${window.location.origin}/auth-test`,
          })

          return
        }

        throw tokenError
      }

      setClaims(
        decodeJwtPayload(
          tokenResult.accessToken,
        ),
      )

      const workspaceResponse =
        await fetch(
          '/api/auth/entra/workspaces',
          {
            headers: {
              Authorization:
                `Bearer ${tokenResult.accessToken}`,
            },
          },
        )

      if (!workspaceResponse.ok) {
        throw new Error(
          `Workspace discovery returned ${workspaceResponse.status} ${workspaceResponse.statusText}`,
        )
      }

      const workspaces =
        await workspaceResponse.json() as ArtyWorkspace[]

      if (workspaces.length === 0) {
        throw new Error(
          'No Arty workspaces are available for this identity.',
        )
      }

      /*
       * The diagnostic page intentionally
       * selects the first authorized context.
       * Production selection is handled by
       * ArtySessionProvider.
       */
      const workspace =
        workspaces[0]

      setSelectedWorkspace(
        workspace,
      )

      const response =
        await fetch(
          '/api/auth/entra/context/workspace',
          {
            method: 'POST',

            headers: {
              Authorization:
                `Bearer ${tokenResult.accessToken}`,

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
          `Arty API returned ${response.status} ${response.statusText}`,
        )
      }

      const securityContext =
        await response.json()

      setContextResult(
        JSON.stringify(
          securityContext,
          null,
          2,
        ),
      )

      const protectedResponse =
        await fetch(
          '/api/organizations',
          {
            headers: {
              Authorization:
                `Bearer ${securityContext.token}`,
            },
          },
        )

      if (!protectedResponse.ok) {
        throw new Error(
          `Protected Arty API returned ${protectedResponse.status} ${protectedResponse.statusText}`,
        )
      }

      setProtectedResult(
        JSON.stringify(
          await protectedResponse.json(),
          null,
          2,
        ),
      )
    } catch (caught) {
      setError(
        caught instanceof Error
          ? caught.message
          : 'Authentication failed.',
      )
    } finally {
      setLoading(false)
    }
  }

  return (
    <Box
      sx={{
        maxWidth: 760,
        mx: 'auto',
        mt: 8,
        px: 3,
      }}
    >
      <Paper sx={{ p: 4 }}>
        <Stack spacing={3}>
          <Box>
            <Typography variant="h4">
              Entra Authentication Test
            </Typography>

            <Typography
              color="text.secondary"
              sx={{ mt: 1 }}
            >
              Validates the complete
              Entra to Arty workspace
              identity flow.
            </Typography>
          </Box>

          <Button
            variant="contained"
            onClick={authenticate}
            disabled={loading}
          >
            {loading
              ? 'Authenticating...'
              : 'Validate Microsoft sign-in'}
          </Button>

          {loading && (
            <CircularProgress
              size={28}
            />
          )}

          {error && (
            <Alert severity="error">
              {error}
            </Alert>
          )}

          {claims && (
            <Stack spacing={1}>
              <Typography variant="h6">
                API Access Token Claims
              </Typography>

              <Typography>
                tid: {claims.tid ?? '(missing)'}
              </Typography>

              <Typography>
                oid: {claims.oid ?? '(missing)'}
              </Typography>

              <Typography>
                sub: {claims.sub ?? '(missing)'}
              </Typography>

              <Typography>
                aud: {claims.aud ?? '(missing)'}
              </Typography>

              <Typography>
                scp: {claims.scp ?? '(missing)'}
              </Typography>

              <Typography>
                iss: {claims.iss ?? '(missing)'}
              </Typography>
            </Stack>
          )}

          {selectedWorkspace && (
            <Alert severity="info">
              Selected diagnostic workspace:{' '}
              {
                selectedWorkspace
                  .targetOrganizationName
              }{' '}
              ({selectedWorkspace.accessPath})
            </Alert>
          )}

          {protectedResult && (
            <Alert severity="success">
              Protected Arty API access
              validated successfully.
              <pre>
                {protectedResult}
              </pre>
            </Alert>
          )}

          {contextResult && (
            <Alert severity="success">
              Arty workspace context
              established successfully.
              <pre>
                {contextResult}
              </pre>
            </Alert>
          )}
        </Stack>
      </Paper>
    </Box>
  )
}
