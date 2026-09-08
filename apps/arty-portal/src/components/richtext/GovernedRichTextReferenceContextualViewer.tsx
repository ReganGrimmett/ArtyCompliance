import CloseRoundedIcon
  from '@mui/icons-material/CloseRounded'

import OpenInNewRoundedIcon
  from '@mui/icons-material/OpenInNewRounded'

import {
  Alert,
  Box,
  Button,
  Chip,
  CircularProgress,
  Divider,
  Drawer,
  IconButton,
  Stack,
  Typography,
} from '@mui/material'

import {
  useEffect,
  useMemo,
  useState,
} from 'react'

import {
  useNavigate,
} from 'react-router-dom'

import {
  resolveGovernedRichTextReference,
} from '../../services/api/governedRichTextReferences'

import type {
  GovernedRichTextReferenceApiTarget,
} from '../../services/api/governedRichTextReferences'

import {
  buildGovernedRichTextReferenceTargetRoute,
  governedRichTextReferenceOpenEventName,
} from './GovernedRichTextReferenceNavigation'

import type {
  GovernedRichTextReferenceOpenEventDetail,
} from './GovernedRichTextReferenceNavigation'

import {
  dispatchGovernedRichTextReferenceResolution,
} from './GovernedRichTextReferenceResolution'

type OpenRequest = {
  organizationId: string

  target:
    GovernedRichTextReferenceOpenEventDetail[
      'target'
    ]

  currentAssessmentId:
    string |
    null
}

function formatTargetType(
  value: string,
) {
  return value
    .replace(
      /([a-z])([A-Z])/g,
      '$1 $2',
    )
    .replace(
      'Poam',
      'POA&M',
    )
}

function formatUpdatedAt(
  value:
    string |
    null |
    undefined,
) {
  if (!value) {
    return null
  }

  const parsed =
    new Date(
      value,
    )

  if (
    Number.isNaN(
      parsed.getTime(),
    )
  ) {
    return null
  }

  return parsed.toLocaleString()
}

export default function GovernedRichTextReferenceContextualViewer() {
  const navigate =
    useNavigate()

  const [
    request,
    setRequest,
  ] =
    useState<
      OpenRequest |
      null
    >(
      null,
    )

  const [
    target,
    setTarget,
  ] =
    useState<
      GovernedRichTextReferenceApiTarget |
      null
    >(
      null,
    )

  const [
    loading,
    setLoading,
  ] =
    useState(
      false,
    )

  const [
    error,
    setError,
  ] =
    useState<
      string |
      null
    >(
      null,
    )

  useEffect(
    () => {
      const handleOpen =
        (
          rawEvent:
            Event,
        ) => {
          const event =
            rawEvent as
              CustomEvent<
                GovernedRichTextReferenceOpenEventDetail
              >

          const detail =
            event.detail

          if (
            !detail ||
            !detail.organizationId
              ?.trim() ||
            !detail.target
          ) {
            return
          }

          /*
           * The app-level contextual viewer owns the request.
           * Prevent the navigation helper from immediately
           * performing its fallback route.
           */
          event.preventDefault()

          setLoading(
            true,
          )

          setTarget(
            null,
          )

          setError(
            null,
          )

          setRequest({
            organizationId:
              detail.organizationId,
            target:
              detail.target,
            currentAssessmentId:
              detail.currentAssessmentId,
          })
        }

      window.addEventListener(
        governedRichTextReferenceOpenEventName,
        handleOpen,
      )

      return () => {
        window.removeEventListener(
          governedRichTextReferenceOpenEventName,
          handleOpen,
        )
      }
    },
    [],
  )

  useEffect(
    () => {
      if (!request) {
        return
      }

      const controller =
        new AbortController()

      void resolveGovernedRichTextReference(
        request.organizationId,
        request.target,
        request.currentAssessmentId,
        controller.signal,
      )
        .then(
          resolved => {
            if (
              controller.signal
                .aborted
            ) {
              return
            }

            dispatchGovernedRichTextReferenceResolution(
              resolved,
              'resolved',
              resolved.displayLabel,
            )

            setTarget(
              resolved,
            )
          },
        )
        .catch(
          caught => {
            if (
              controller.signal
                .aborted
            ) {
              return
            }

            dispatchGovernedRichTextReferenceResolution(
              request.target,
              'broken',
            )

            setTarget(
              null,
            )

            setError(
              caught instanceof
                Error
                ? (
                    'This Arty reference is unavailable in the current access context.'
                  )
                : (
                    'This Arty reference could not be opened.'
                  ),
            )
          },
        )
        .finally(
          () => {
            if (
              !controller.signal
                .aborted
            ) {
              setLoading(
                false,
              )
            }
          },
        )

      return () => {
        controller.abort()
      }
    },
    [
      request,
    ],
  )

  const fullWorkspaceRoute =
    useMemo(
      () =>
        target
          ? buildGovernedRichTextReferenceTargetRoute(
              target,
              request
                ?.currentAssessmentId ??
                null,
            )
          : null,
      [
        request
          ?.currentAssessmentId,
        target,
      ],
    )

  const updatedAt =
    formatUpdatedAt(
      target?.updatedAtUtc,
    )

  function close() {
    setRequest(
      null,
    )

    setTarget(
      null,
    )

    setError(
      null,
    )

    setLoading(
      false,
    )
  }

  function openFullWorkspace() {
    if (!fullWorkspaceRoute) {
      return
    }

    close()

    navigate(
      fullWorkspaceRoute,
    )
  }

  return (
    <Drawer
      anchor="right"
      open={
        Boolean(
          request,
        )
      }
      onClose={
        close
      }
      ModalProps={{
        keepMounted:
          false,
      }}
      sx={{
        '& .MuiDrawer-paper': {
          width: {
            xs:
              '100%',
            sm:
              480,
            lg:
              560,
          },
          maxWidth:
            '100vw',
          boxSizing:
            'border-box',
          bgcolor:
            'background.paper',
        },
      }}
    >
      <Stack
        sx={{
          height:
            '100%',
        }}
      >
        <Stack
          direction="row"
          spacing={1.5}
          sx={{
            alignItems:
              'flex-start',
            justifyContent:
              'space-between',
            px: {
              xs:
                2,
              sm:
                2.5,
            },
            py:
              2,
          }}
        >
          <Box
            sx={{
              minWidth:
                0,
            }}
          >
            <Typography
              variant="overline"
              color="primary.main"
              sx={{
                fontWeight:
                  800,
                letterSpacing:
                  0.8,
              }}
            >
              ARTY CONTEXTUAL VIEW
            </Typography>

            <Typography
              variant="h6"
              sx={{
                mt:
                  0.25,
                fontWeight:
                  800,
              }}
            >
              {loading
                ? 'Authorizing reference…'
                : target
                  ? target.displayLabel
                  : 'Arty Reference'}
            </Typography>
          </Box>

          <IconButton
            aria-label="Close contextual view"
            onClick={
              close
            }
          >
            <CloseRoundedIcon />
          </IconButton>
        </Stack>

        <Divider />

        <Box
          sx={{
            flex:
              1,
            overflowY:
              'auto',
            px: {
              xs:
                2,
              sm:
                2.5,
            },
            py:
              2.5,
          }}
        >
          {loading && (
            <Stack
              direction="row"
              spacing={1.5}
              sx={{
                alignItems:
                  'center',
                py:
                  3,
              }}
            >
              <CircularProgress
                size={22}
              />

              <Typography
                color="text.secondary"
              >
                Re-authorizing this reference against the current security context…
              </Typography>
            </Stack>
          )}

          {!loading &&
            error && (
              <Alert
                severity="warning"
              >
                {error}
              </Alert>
            )}

          {!loading &&
            !error &&
            target && (
              <Stack
                spacing={2.5}
              >
                <Stack
                  direction="row"
                  spacing={1}
                  sx={{
                    flexWrap:
                      'wrap',
                    gap:
                      1,
                  }}
                >
                  <Chip
                    size="small"
                    label={
                      formatTargetType(
                        target.targetObjectType,
                      )
                    }
                  />

                  {target.status && (
                    <Chip
                      size="small"
                      variant="outlined"
                      label={
                        target.status
                      }
                    />
                  )}

                  {target.targetVersionId && (
                    <Chip
                      size="small"
                      variant="outlined"
                      label="Pinned version"
                    />
                  )}
                </Stack>

                {target.secondaryLabel && (
                  <Box>
                    <Typography
                      variant="caption"
                      color="text.secondary"
                    >
                      Context
                    </Typography>

                    <Typography
                      variant="body2"
                      sx={{
                        mt:
                          0.35,
                      }}
                    >
                      {
                        target.secondaryLabel
                      }
                    </Typography>
                  </Box>
                )}

                <Divider />

                <Box>
                  <Typography
                    variant="subtitle2"
                    sx={{
                      fontWeight:
                        800,
                    }}
                  >
                    Reference Identity
                  </Typography>

                  <Stack
                    spacing={1.25}
                    sx={{
                      mt:
                        1.25,
                    }}
                  >
                    <Box>
                      <Typography
                        variant="caption"
                        color="text.secondary"
                      >
                        Object Type
                      </Typography>

                      <Typography
                        variant="body2"
                      >
                        {
                          formatTargetType(
                            target.targetObjectType,
                          )
                        }
                      </Typography>
                    </Box>

                    <Box>
                      <Typography
                        variant="caption"
                        color="text.secondary"
                      >
                        Object ID
                      </Typography>

                      <Typography
                        variant="body2"
                        sx={{
                          overflowWrap:
                            'anywhere',
                          fontFamily:
                            'monospace',
                        }}
                      >
                        {
                          target.targetObjectId
                        }
                      </Typography>
                    </Box>

                    {target.targetVersionId && (
                      <Box>
                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          Exact Version ID
                        </Typography>

                        <Typography
                          variant="body2"
                          sx={{
                            overflowWrap:
                              'anywhere',
                            fontFamily:
                              'monospace',
                          }}
                        >
                          {
                            target.targetVersionId
                          }
                        </Typography>
                      </Box>
                    )}

                    {target.targetSectionId && (
                      <Box>
                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          Exact Section
                        </Typography>

                        <Typography
                          variant="body2"
                          sx={{
                            overflowWrap:
                              'anywhere',
                          }}
                        >
                          {
                            target.targetSectionId
                          }
                        </Typography>
                      </Box>
                    )}

                    {updatedAt && (
                      <Box>
                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          Last Updated
                        </Typography>

                        <Typography
                          variant="body2"
                        >
                          {updatedAt}
                        </Typography>
                      </Box>
                    )}
                  </Stack>
                </Box>
              </Stack>
            )}
        </Box>

        <Divider />

        <Stack
          direction={{
            xs:
              'column',
            sm:
              'row',
          }}
          spacing={1}
          sx={{
            px: {
              xs:
                2,
              sm:
                2.5,
            },
            py:
              2,
            justifyContent:
              'flex-end',
          }}
        >
          <Button
            variant="text"
            onClick={
              close
            }
          >
            Close
          </Button>

          {target &&
            fullWorkspaceRoute && (
              <Button
                variant="contained"
                endIcon={
                  <OpenInNewRoundedIcon />
                }
                onClick={
                  openFullWorkspace
                }
              >
                Open Full Workspace
              </Button>
            )}
        </Stack>
      </Stack>
    </Drawer>
  )
}
