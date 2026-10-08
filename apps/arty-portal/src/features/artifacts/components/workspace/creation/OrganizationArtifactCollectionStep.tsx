import {
  useEffect,
  useState,
} from 'react'

import {
  Alert,
  Button,
  MenuItem,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import {
  Link,
} from 'react-router-dom'

import {
  readTestConnections,
} from '../../../../../services/api/artimationRecipeTests'

import type {
  TestConnection,
} from '../../../../../services/api/artimationRecipeTests'

import {
  parseExpectedFileExtensions,
} from '../../../models/organizationArtifactCreationModel'

import type {
  OrganizationArtifactCollectionMethod,
  OrganizationArtifactCreationDraft,
} from '../../../models/organizationArtifactCreationModel'

type Props = {
  organizationId: string
  canViewAuthenticationSources: boolean
  canCreateAuthenticationSources: boolean
  draft:
    OrganizationArtifactCreationDraft
  onChange: (
    value:
      OrganizationArtifactCreationDraft,
  ) => void
}

export default function OrganizationArtifactCollectionStep(
  props: Props,
) {
  const [
    authenticationSources,
    setAuthenticationSources,
  ] =
    useState<
      TestConnection[]
    >([])

  const [
    authenticationSourceQuery,
    setAuthenticationSourceQuery,
  ] =
    useState(
      '',
    )

  const [
    authenticationSourcesLoading,
    setAuthenticationSourcesLoading,
  ] =
    useState(
      false,
    )

  const [
    authenticationSourcesError,
    setAuthenticationSourcesError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  useEffect(
    () => {
      if (
        props.draft.collectionMethod !==
          'Automatic' ||
        !props.canViewAuthenticationSources
      ) {
        return
      }

      const controller =
        new AbortController()

      const timer =
        window.setTimeout(
          () => {
            setAuthenticationSourcesLoading(
              true,
            )

            setAuthenticationSourcesError(
              null,
            )

            void readTestConnections(
              props.organizationId,
              controller.signal,
              0,
              authenticationSourceQuery.trim(),
            )
              .then(
                result => {
                  if (
                    controller.signal.aborted
                  ) {
                    return
                  }

                  setAuthenticationSources(
                    result.items.filter(
                      item =>
                        item.currentPublishedVersionNumber !==
                        null,
                    ),
                  )
                },
              )
              .catch(
                caught => {
                  if (
                    controller.signal.aborted
                  ) {
                    return
                  }

                  setAuthenticationSourcesError(
                    caught instanceof Error
                      ? caught.message
                      : 'Authentication Sources could not be loaded.',
                  )
                },
              )
              .finally(
                () => {
                  if (
                    !controller.signal.aborted
                  ) {
                    setAuthenticationSourcesLoading(
                      false,
                    )
                  }
                },
              )
          },
          250,
        )

      return () => {
        window.clearTimeout(
          timer,
        )

        controller.abort()
      }
    },
    [
      authenticationSourceQuery,
      props.canViewAuthenticationSources,
      props.draft.collectionMethod,
      props.organizationId,
    ],
  )

  const extensions =
    parseExpectedFileExtensions(
      props.draft
        .expectedFileExtensions,
    )

  return (
    <Stack spacing={2.25}>
      <div>
        <Typography
          variant="h6"
          sx={{
            fontWeight:
              800,
          }}
        >
          Collection Configuration
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
        >
          Define the Artifact's collection intent and evidence expectations. Actual uploads remain subject to Arty's server-side upload policy.
        </Typography>
      </div>

      <TextField
        select
        fullWidth
        label="Collection Method"
        value={
          props.draft
            .collectionMethod
        }
        onChange={
          event =>
            props.onChange({
              ...props.draft,

              collectionMethod:
                event.target
                  .value as
                  OrganizationArtifactCollectionMethod,
            })
        }
      >
        <MenuItem value="Manual">
          Manual
        </MenuItem>

        <MenuItem value="Automatic">
          Automatic
        </MenuItem>
      </TextField>

      {props.draft
        .collectionMethod ===
        'Automatic' && (
        <Stack spacing={1.5}>
          <Alert severity="info">
            Choose the saved sign-in context for this Artifact. When several Artifacts use the same Authentication Source, ARTY can collect them in order after one verified sign-in.
          </Alert>

          {props.canViewAuthenticationSources ? (
            <>
              <TextField
                fullWidth
                label="Search Authentication Sources"
                value={
                  authenticationSourceQuery
                }
                onChange={
                  event =>
                    setAuthenticationSourceQuery(
                      event.target.value,
                    )
                }
                helperText="Authentication Sources are reusable sign-in contexts managed by authorized administrators."
              />

              <TextField
                select
                fullWidth
                label="Authentication Source"
                value={
                  props.draft
                    .authenticationSourceId
                }
                disabled={
                  authenticationSourcesLoading
                }
                onChange={
                  event => {
                    const selected =
                      authenticationSources.find(
                        item =>
                          item.id ===
                          event.target.value,
                      )

                    props.onChange({
                      ...props.draft,
                      authenticationSourceId:
                        event.target.value,
                      authenticationSourceName:
                        selected?.key ??
                        '',
                    })
                  }
                }
                helperText={
                  authenticationSourcesLoading
                    ? 'Loading approved Authentication Sources...'
                    : 'Select once here or set it later in the Artifact Automation settings.'
                }
              >
                <MenuItem value="">
                  Set after Artifact creation
                </MenuItem>

                {authenticationSources.map(
                  item => (
                    <MenuItem
                      key={
                        item.id
                      }
                      value={
                        item.id
                      }
                    >
                      {item.key}
                    </MenuItem>
                  ),
                )}
              </TextField>

              {authenticationSourcesError && (
                <Alert severity="warning">
                  {authenticationSourcesError}
                </Alert>
              )}

              {!authenticationSourcesLoading &&
                !authenticationSourcesError &&
                authenticationSources.length ===
                  0 && (
                  <Alert severity="info">
                    No active Authentication Sources match this search.
                  </Alert>
                )}
            </>
          ) : (
            <Alert severity="info">
              An administrator can assign the Authentication Source after creation. Your current role does not include Authentication Source viewing.
            </Alert>
          )}

          {props.canCreateAuthenticationSources && (
            <Button
              component={
                Link
              }
              to="/compliance/artimation/connections"
              variant="outlined"
              sx={{
                alignSelf:
                  'flex-start',
              }}
            >
              Manage Authentication Sources
            </Button>
          )}
        </Stack>
      )}

      <TextField
        fullWidth
        label="Source System"
        placeholder="Example: Microsoft 365, CrowdStrike, Intune"
        value={
          props.draft.sourceSystem
        }
        slotProps={{
          htmlInput: {
            maxLength:
              250,
          },
        }}
        onChange={
          event =>
            props.onChange({
              ...props.draft,
              sourceSystem:
                event.target.value,
            })
        }
      />

      <TextField
        fullWidth
        label="Expected Filename Pattern"
        placeholder="Example: access-review-*"
        value={
          props.draft
            .expectedFileNamePattern
        }
        slotProps={{
          htmlInput: {
            maxLength:
              500,
          },
        }}
        helperText="Optional collection expectation. This does not bypass upload security validation."
        onChange={
          event =>
            props.onChange({
              ...props.draft,

              expectedFileNamePattern:
                event.target.value,
            })
        }
      />

      <TextField
        fullWidth
        multiline
        minRows={2}
        label="Expected File Extensions"
        placeholder=".pdf, .xlsx, .csv"
        value={
          props.draft
            .expectedFileExtensions
        }
        helperText={
          extensions.length ===
          0
            ? 'Optional. Separate extensions with commas, semicolons, or new lines.'
            : `${extensions.length} normalized extension${extensions.length === 1 ? '' : 's'}: ${extensions.join(', ')}`
        }
        onChange={
          event =>
            props.onChange({
              ...props.draft,

              expectedFileExtensions:
                event.target.value,
            })
        }
      />

      <TextField
        fullWidth
        multiline
        minRows={4}
        label="Collection Instructions"
        value={
          props.draft
            .collectionInstructions
        }
        slotProps={{
          htmlInput: {
            maxLength:
              12000,
          },
        }}
        helperText={
          props.draft
            .collectionMethod ===
          'Automatic'
            ? 'Describe the intended evidence outcome. ARTY manages the technical execution details in the Artifact Automation workspace.'
            : undefined
        }
        onChange={
          event =>
            props.onChange({
              ...props.draft,

              collectionInstructions:
                event.target.value,
            })
        }
      />

      <TextField
        fullWidth
        multiline
        minRows={4}
        label="Reviewer Guidance"
        value={
          props.draft
            .reviewerGuidance
        }
        slotProps={{
          htmlInput: {
            maxLength:
              12000,
          },
        }}
        onChange={
          event =>
            props.onChange({
              ...props.draft,

              reviewerGuidance:
                event.target.value,
            })
        }
      />
    </Stack>
  )
}
