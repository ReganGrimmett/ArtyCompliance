import {
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
} from 'react'

import {
  Alert,
  Box,
  Button,
  Chip,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  FormControl,
  InputLabel,
  MenuItem,
  Paper,
  Select,
  Stack,
  Typography,
} from '@mui/material'

import {
  artyPermissions as P,
  hasPermission,
} from '../../../../auth/permissions'

import {
  useArtySession,
} from '../../../../auth/ArtySessionContext'

import {
  activateComplianceDefenderEnrollment,
  complianceDefenderEnrollmentErrorMessage,
  downloadComplianceDefenderOnboardingPackage,
  getCurrentComplianceDefenderEnrollment,
  listComplianceDefenderMicrosoftSources,
  revokeComplianceDefenderEnrollment,
  type ComplianceDefenderEnrollmentState,
  type ComplianceDefenderEnrollmentStatus,
  type ComplianceDefenderMicrosoftSourceOption,
} from '../../../../services/api/complianceDefenderConnectionEnrollment'

type Props =
  Readonly<{
    targetKind: string
    targetId: string
    connectionId: string | null
    connectionVersionId: string | null
    disabled: boolean
    onServerMutation: () => void
  }>

function formatDate(
  value: string,
) {
  const parsed =
    new Date(
      value,
    )

  if (
    Number.isNaN(
      parsed.getTime(),
    )
  ) {
    return 'Not available'
  }

  return new Intl.DateTimeFormat(
    undefined,
    {
      dateStyle:
        'medium',

      timeStyle:
        'short',
    },
  ).format(
    parsed,
  )
}

function statusColor(
  value: ComplianceDefenderEnrollmentStatus
    | 'NotStarted',
): 'success' | 'error' | 'warning' | 'info' | 'default' {
  switch (value) {
    case 'Activated':
    case 'Validated':
      return 'success'

    case 'Expired':
    case 'Failed':
      return 'error'

    case 'Submitted':
      return 'warning'

    case 'Pending':
      return 'info'

    default:
      return 'default'
  }
}

function statusLabel(
  value: ComplianceDefenderEnrollmentStatus
    | 'NotStarted',
) {
  switch (value) {
    case 'NotStarted':
      return 'Not connected'

    case 'Pending':
      return 'Waiting for Microsoft setup'

    case 'Submitted':
      return 'Ready to validate'

    case 'Validated':
      return 'Validated'

    case 'Activated':
      return 'Connected'

    case 'Expired':
      return 'Package expired'

    case 'Revoked':
      return 'Cancelled'

    case 'Failed':
      return 'Validation failed'

    default:
      return value
  }
}

function statusDetail(
  value: ComplianceDefenderEnrollmentStatus
    | 'NotStarted',
) {
  switch (value) {
    case 'NotStarted':
      return 'Download the governed onboarding package to begin.'

    case 'Pending':
      return 'The package has been issued. Run the included PowerShell onboarding script with an authorized Microsoft tenant administrator.'

    case 'Submitted':
      return 'Microsoft reported that the required Defender application permission is assigned. Arty has not trusted that callback as proof yet.'

    case 'Validated':
      return 'Arty independently validated Defender application access. Activation can be retried if the canonical connection binding did not complete.'

    case 'Activated':
      return 'The canonical Microsoft Defender Artimation connection is active and bound to Compliance Operations.'

    case 'Expired':
      return 'The one-time onboarding package expired before completion. Generate a new package.'

    case 'Revoked':
      return 'This onboarding enrollment is no longer valid.'

    case 'Failed':
      return 'The onboarding enrollment failed validation. Review the returned error before retrying.'

    default:
      return ''
  }
}

function saveBlob(
  blob: Blob,
  fileName: string,
) {
  const url =
    URL.createObjectURL(
      blob,
    )

  const anchor =
    document.createElement(
      'a',
    )

  anchor.href =
    url

  anchor.download =
    fileName

  document.body.appendChild(
    anchor,
  )

  anchor.click()
  anchor.remove()

  URL.revokeObjectURL(
    url,
  )
}

export default function
  ComplianceDefenderConnectionOnboardingPanel(
    props: Props,
  ) {
  const {
    context,
  } =
    useArtySession()

  const connectionBound =
    Boolean(
      props.connectionId &&
      props.connectionVersionId,
    )

  const incompleteBinding =
    Boolean(
      props.connectionId,
    ) !==
    Boolean(
      props.connectionVersionId,
    )

  const canConfigure =
    useMemo(
      () =>
        !props.disabled &&
        props.targetKind ===
          'Organization' &&
        context?.targetOrganizationId ===
          props.targetId &&
        context?.accessPath !==
          'ExternalGrant' &&

        hasPermission(
          context?.permissions,
          P.complianceSourcesConfigure,
        ),
      [
        context,
        props.disabled,
        props.targetId,
        props.targetKind,
      ],
    )

  const [
    enrollment,
    setEnrollment,
  ] =
    useState<
      ComplianceDefenderEnrollmentState
      | null
    >(
      null,
    )

  const [
    sourceOptions,
    setSourceOptions,
  ] =
    useState<
      ComplianceDefenderMicrosoftSourceOption[]
    >(
      [],
    )

  const [
    selectedSourceId,
    setSelectedSourceId,
  ] =
    useState(
      '',
    )

  const [
    loadedTargetId,
    setLoadedTargetId,
  ] =
    useState<string | null>(
      null,
    )

  const [
    busyAction,
    setBusyAction,
  ] =
    useState<
      'download'
      | 'activate'
      | 'revoke'
      | 'refresh'
      | null
    >(
      null,
    )

  const [
    notice,
    setNotice,
  ] =
    useState<string | null>(
      null,
    )

  const [
    error,
    setError,
  ] =
    useState<string | null>(
      null,
    )

  const [
    revokeOpen,
    setRevokeOpen,
  ] =
    useState(
      false,
    )

  const pollInFlight =
    useRef(
      false,
    )

  const [
    expiredEnrollmentId,
    setExpiredEnrollmentId,
  ] =
    useState<string | null>(
      null,
    )

  useEffect(
    () => {
      if (
        !enrollment ||
        enrollment.status !==
          'Pending'
      ) {
        return
      }

      const expiresAt =
        Date.parse(
          enrollment.expiresAtUtc,
        )

      if (
        Number.isNaN(
          expiresAt,
        )
      ) {
        return
      }

      let timer:
        number | undefined

      const scheduleExpirationCheck =
        () => {
          const remaining =
            expiresAt -
            Date.now()

          const delay =
            Math.min(
              Math.max(
                remaining,
                0,
              ),
              60_000,
            )

          timer =
            window.setTimeout(
              () => {
                if (
                  Date.now() >=
                    expiresAt
                ) {
                  setExpiredEnrollmentId(
                    enrollment.enrollmentId,
                  )

                  return
                }

                scheduleExpirationCheck()
              },
              delay,
            )
        }

      scheduleExpirationCheck()

      return () => {
        if (
          timer !==
            undefined
        ) {
          window.clearTimeout(
            timer,
          )
        }
      }
    },
    [
      enrollment,
    ],
  )

  const effectiveStatus:
    ComplianceDefenderEnrollmentStatus
    | 'NotStarted' =
    enrollment?.status ===
        'Pending' &&
      expiredEnrollmentId ===
        enrollment.enrollmentId
      ? 'Expired'
      : (
          enrollment?.status ??
          'NotStarted'
        )

  const loading =
    canConfigure &&
    !connectionBound &&
    !incompleteBinding &&
    loadedTargetId !==
      props.targetId

  const load =
    useCallback(
      async (
        signal?:
          AbortSignal,
      ) => {
        if (
          !canConfigure ||
          connectionBound ||
          incompleteBinding
        ) {
          return
        }

        try {
          const [
            current,
            options,
          ] =
            await Promise.all([
              getCurrentComplianceDefenderEnrollment(
                props.targetId,
                signal,
              ),

              listComplianceDefenderMicrosoftSources(
                props.targetId,
                signal,
              ),
            ])

          if (
            signal?.aborted
          ) {
            return
          }

          setError(
            null,
          )

          setEnrollment(
            current,
          )

          setSourceOptions(
            options,
          )

          setSelectedSourceId(
            previous =>
              options.some(
                option =>
                  option.microsoftSourceId ===
                    previous,
              )
                ? previous
                : (
                    options.length ===
                      1
                      ? options[0]
                          .microsoftSourceId
                      : ''
                  ),
          )

          setLoadedTargetId(
            props.targetId,
          )
        } catch (caught) {
          if (
            signal?.aborted
          ) {
            return
          }

          setEnrollment(
            null,
          )

          setSourceOptions(
            [],
          )

          setSelectedSourceId(
            '',
          )

          setError(
            complianceDefenderEnrollmentErrorMessage(
              caught,
            ),
          )

          setLoadedTargetId(
            props.targetId,
          )
        }
      },
      [
        canConfigure,
        connectionBound,
        incompleteBinding,
        props.targetId,
      ],
    )

  useEffect(
    () => {
      const controller =
        new AbortController()

      const task =
        window.setTimeout(
          () => {
            void load(
              controller.signal,
            )
          },
          0,
        )

      return () => {
        window.clearTimeout(
          task,
        )

        controller.abort()
      }
    },
    [
      load,
    ],
  )

  /*
   * STEP240PD2_DEFENDER_PERSISTED_STATUS_POLL
   *
   * Poll only Arty's persisted enrollment state while the external
   * administrator step is pending. This does not contact Microsoft,
   * run synchronization, or implicitly activate the connection.
   */
  useEffect(
    () => {
      if (
        !canConfigure ||
        connectionBound ||
        effectiveStatus !==
          'Pending'
      ) {
        return
      }

      const controller =
        new AbortController()

      const poll =
        async () => {
          if (
            pollInFlight.current
          ) {
            return
          }

          pollInFlight.current =
            true

          try {
            const current =
              await getCurrentComplianceDefenderEnrollment(
                props.targetId,
                controller.signal,
              )

            if (
              !controller.signal
                .aborted
            ) {
              setEnrollment(
                current,
              )
            }
          } catch (caught) {
            if (
              !controller.signal
                .aborted
            ) {
              setError(
                complianceDefenderEnrollmentErrorMessage(
                  caught,
                ),
              )
            }
          } finally {
            pollInFlight.current =
              false
          }
        }

      const timer =
        window.setInterval(
          () => {
            void poll()
          },
          4000,
        )

      return () => {
        window.clearInterval(
          timer,
        )

        controller.abort()
      }
    },
    [
      canConfigure,
      connectionBound,
      effectiveStatus,
      props.targetId,
    ],
  )

  const refresh =
    async () => {
      if (
        busyAction
      ) {
        return
      }

      setBusyAction(
        'refresh',
      )

      setNotice(
        null,
      )

      try {
        await load()
      } finally {
        setBusyAction(
          null,
        )
      }
    }

  const downloadPackage =
    async () => {
      if (
        !canConfigure ||
        busyAction ||
        sourceOptions.length ===
          0 ||
        (
          sourceOptions.length >
            1 &&
          !selectedSourceId
        )
      ) {
        return
      }

      setBusyAction(
        'download',
      )

      setError(
        null,
      )

      setNotice(
        null,
      )

      try {
        const sourceId =
          selectedSourceId ||
          sourceOptions[0]
            ?.microsoftSourceId ||
          null

        const result =
          await downloadComplianceDefenderOnboardingPackage(
            props.targetId,
            sourceId,
          )

        saveBlob(
          result.blob,
          result.fileName,
        )

        const current =
          await getCurrentComplianceDefenderEnrollment(
            props.targetId,
          )

        setEnrollment(
          current,
        )

        setNotice(
          `Onboarding package downloaded. It expires ${formatDate(
            result.expiresAtUtc,
          )}. Extract it and run Connect-ArtyDefender.ps1 with an authorized Microsoft tenant administrator.`,
        )
      } catch (caught) {
        setError(
          complianceDefenderEnrollmentErrorMessage(
            caught,
          ),
        )
      } finally {
        setBusyAction(
          null,
        )
      }
    }

  const activate =
    async () => {
      if (
        !canConfigure ||
        !enrollment ||
        busyAction ||
        ![
          'Submitted',
          'Validated',
        ].includes(
          enrollment.status,
        )
      ) {
        return
      }

      setBusyAction(
        'activate',
      )

      setError(
        null,
      )

      setNotice(
        null,
      )

      try {
        const result =
          await activateComplianceDefenderEnrollment(
            props.targetId,
            enrollment.enrollmentId,
            enrollment.concurrencyToken,
          )

        setEnrollment(
          result,
        )

        if (
          result.status ===
            'Activated'
        ) {
          setNotice(
            'Microsoft Defender was independently validated and the canonical Compliance Operations connection was activated.',
          )

          props.onServerMutation()
        }
      } catch (caught) {
        setError(
          complianceDefenderEnrollmentErrorMessage(
            caught,
          ),
        )
      } finally {
        setBusyAction(
          null,
        )
      }
    }

  const revoke =
    async () => {
      if (
        !canConfigure ||
        !enrollment ||
        busyAction ||
        enrollment.status ===
          'Activated'
      ) {
        return
      }

      setBusyAction(
        'revoke',
      )

      setError(
        null,
      )

      setNotice(
        null,
      )

      try {
        await revokeComplianceDefenderEnrollment(
          props.targetId,
          enrollment.enrollmentId,
          enrollment.concurrencyToken,
        )

        setEnrollment(
          null,
        )

        setRevokeOpen(
          false,
        )

        setNotice(
          'The Defender onboarding package was cancelled. A new package can now be generated.',
        )
      } catch (caught) {
        setError(
          complianceDefenderEnrollmentErrorMessage(
            caught,
          ),
        )
      } finally {
        setBusyAction(
          null,
        )
      }
    }

  if (
    incompleteBinding
  ) {
    return (
      <Alert
        severity="error"
        variant="outlined"
      >
        Microsoft Defender has an incomplete connection binding. No onboarding or manual connection mutation is permitted until the governed binding is repaired.
      </Alert>
    )
  }

  if (
    connectionBound
  ) {
    return (
      <Paper
        variant="outlined"
        sx={{
          p:
            2,

          borderRadius:
            2,
        }}
      >
        <Stack spacing={1.25}>
          <Stack
            direction="row"
            spacing={1}
            useFlexGap
            sx={{
              alignItems:
                'center',

              flexWrap:
                'wrap',
            }}
          >
            <Typography
              variant="subtitle1"
              component="h4"
              sx={{
                fontWeight:
                  750,
              }}
            >
              Microsoft Defender for Endpoint
            </Typography>

            <Chip
              size="small"
              label="Connected"
              color="success"
              variant="outlined"
            />
          </Stack>

          <Typography
            variant="body2"
            color="text.secondary"
          >
            The canonical Microsoft Defender Artimation connection is active and bound to this Data Source. Credential material remains governed separately and is not stored in Compliance Operations settings.
          </Typography>

          <Alert
            severity="info"
            variant="outlined"
          >
            An activated Defender enrollment cannot be cancelled here. Future disable or connection-version changes must use governed connection management.
          </Alert>
        </Stack>
      </Paper>
    )
  }

  return (
    <Paper
      variant="outlined"
      aria-label="Microsoft Defender onboarding"
      aria-busy={
        loading ||
        busyAction !==
          null
      }
      sx={{
        p:
          2,

        borderRadius:
          2,

        minWidth:
          0,
      }}
    >
      <Stack spacing={2}>
        <Stack
          direction={{
            xs:
              'column',

            sm:
              'row',
          }}
          spacing={1}
          sx={{
            justifyContent:
              'space-between',

            alignItems: {
              xs:
                'flex-start',

              sm:
                'center',
            },
          }}
        >
          <Box>
            <Typography
              variant="subtitle1"
              component="h4"
              sx={{
                fontWeight:
                  750,
              }}
            >
              Microsoft Defender for Endpoint
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
              sx={{
                mt:
                  0.25,
              }}
            >
              Govern the Microsoft application permission, independent Arty validation, and canonical Defender connection activation.
            </Typography>
          </Box>

          <Chip
            size="small"
            label={
              statusLabel(
                effectiveStatus,
              )
            }
            color={
              statusColor(
                effectiveStatus,
              )
            }
            variant="outlined"
          />
        </Stack>

        {!canConfigure && (
          <Alert
            severity="info"
            variant="outlined"
          >
            Connecting Microsoft Defender requires the Compliance Operations Sources Configure permission in a direct Organization context.
          </Alert>
        )}

        {error && (
          <Alert
            severity="error"
            variant="outlined"
            role="alert"
          >
            {error}
          </Alert>
        )}

        {notice && (
          <Alert
            severity="success"
            variant="outlined"
            role="status"
          >
            {notice}
          </Alert>
        )}

        {loading && (
          <Stack
            direction="row"
            spacing={1}
            role="status"
            sx={{
              alignItems:
                'center',
            }}
          >
            <CircularProgress
              size={20}
            />

            <Typography
              variant="body2"
            >
              Loading Defender onboarding state...
            </Typography>
          </Stack>
        )}

        {!loading &&
          canConfigure && (
          <>
            <Alert
              severity="info"
              variant="outlined"
            >
              The onboarding ZIP contains configuration and a short-lived one-time Arty enrollment capability. It does not contain a Microsoft client secret, access token, or the existing Arty Enterprise Application credential.
            </Alert>

            <Box
              component="ol"
              sx={{
                m:
                  0,

                pl:
                  3,

                '& li':
                  {
                    mb:
                      0.75,
                  },
              }}
            >
              <Typography
                component="li"
                variant="body2"
              >
                Download the onboarding ZIP for the approved Arty Enterprise Application source.
              </Typography>

              <Typography
                component="li"
                variant="body2"
              >
                Extract the package and run Connect-ArtyDefender.ps1 in PowerShell while signed in with an authorized Microsoft tenant administrator. The script dynamically locates and grants the Machine.Read.All application role to the existing Arty service principal.
              </Typography>

              <Typography
                component="li"
                variant="body2"
              >
                Return to Arty after the script reports completion. The enrollment will move to Submitted; Arty still treats that callback only as an administrator claim.
              </Typography>

              <Typography
                component="li"
                variant="body2"
              >
                Select Validate &amp; activate. Arty will independently acquire its application token and execute a guarded Microsoft Defender API request before creating and binding the canonical connection.
              </Typography>
            </Box>

            <Alert
              severity={
                effectiveStatus ===
                  'Expired'
                  ? 'warning'
                  : 'info'
              }
              variant="outlined"
            >
              {statusDetail(
                effectiveStatus,
              )}

              {enrollment &&
                effectiveStatus !==
                  'Expired' && (
                <>
                  {' '}
                  Package expiration: {
                    formatDate(
                      enrollment.expiresAtUtc,
                    )
                  }.
                </>
              )}
            </Alert>

            {(
              effectiveStatus ===
                'NotStarted' ||
              effectiveStatus ===
                'Expired'
            ) && (
              <Stack spacing={1.25}>
                {sourceOptions.length ===
                  0 && (
                  <Alert
                    severity="warning"
                    variant="outlined"
                  >
                    No eligible approved Microsoft Enterprise Application source is available for this Organization. Approve an app-only Microsoft source before onboarding Defender.
                  </Alert>
                )}

                {sourceOptions.length ===
                  1 && (
                  <Typography
                    variant="body2"
                  >
                    Enterprise Application source: {
                      sourceOptions[0]
                        .applicationName
                    } - {
                      sourceOptions[0]
                        .cloudEnvironment
                    } - source version {
                      sourceOptions[0]
                        .versionNumber
                    }
                  </Typography>
                )}

                {sourceOptions.length >
                  1 && (
                  <FormControl
                    fullWidth
                    size="small"
                  >
                    <InputLabel
                      id="defender-microsoft-source-label"
                    >
                      Enterprise Application source
                    </InputLabel>

                    <Select
                      labelId="defender-microsoft-source-label"
                      label="Enterprise Application source"
                      value={
                        selectedSourceId
                      }
                      onChange={
                        event =>
                          setSelectedSourceId(
                            event.target.value,
                          )
                      }
                      disabled={
                        busyAction !==
                          null
                      }
                    >
                      {sourceOptions.map(
                        source => (
                          <MenuItem
                            key={
                              source.microsoftSourceId
                            }
                            value={
                              source.microsoftSourceId
                            }
                          >
                            {source.applicationName} - {source.cloudEnvironment} - source version {source.versionNumber}
                          </MenuItem>
                        ),
                      )}
                    </Select>
                  </FormControl>
                )}

                <Box>
                  <Button
                    variant="contained"
                    onClick={() =>
                      void downloadPackage()
                    }
                    disabled={
                      sourceOptions.length ===
                        0 ||
                      (
                        sourceOptions.length >
                          1 &&
                        !selectedSourceId
                      ) ||
                      busyAction !==
                        null
                    }
                  >
                    {busyAction ===
                      'download'
                      ? 'Preparing package...'
                      : effectiveStatus ===
                          'Expired'
                        ? 'Download new onboarding package'
                        : 'Download onboarding package'}
                  </Button>
                </Box>
              </Stack>
            )}

            {effectiveStatus ===
              'Pending' && (
              <Stack
                direction={{
                  xs:
                    'column',

                  sm:
                    'row',
                }}
                spacing={1}
                useFlexGap
              >
                <Button
                  variant="outlined"
                  onClick={() =>
                    void refresh()
                  }
                  disabled={
                    busyAction !==
                      null
                  }
                >
                  {busyAction ===
                    'refresh'
                    ? 'Refreshing...'
                    : 'Refresh status'}
                </Button>

                <Button
                  color="error"
                  variant="text"
                  onClick={() =>
                    setRevokeOpen(
                      true,
                    )
                  }
                  disabled={
                    busyAction !==
                      null
                  }
                >
                  Cancel onboarding
                </Button>
              </Stack>
            )}

            {(
              effectiveStatus ===
                'Submitted' ||
              effectiveStatus ===
                'Validated'
            ) && (
              <Stack
                direction={{
                  xs:
                    'column',

                  sm:
                    'row',
                }}
                spacing={1}
                useFlexGap
              >
                <Button
                  variant="contained"
                  onClick={() =>
                    void activate()
                  }
                  disabled={
                    busyAction !==
                      null
                  }
                >
                  {busyAction ===
                    'activate'
                    ? 'Validating Defender access...'
                    : 'Validate & activate'}
                </Button>

                <Button
                  variant="outlined"
                  onClick={() =>
                    void refresh()
                  }
                  disabled={
                    busyAction !==
                      null
                  }
                >
                  Refresh status
                </Button>

                <Button
                  color="error"
                  variant="text"
                  onClick={() =>
                    setRevokeOpen(
                      true,
                    )
                  }
                  disabled={
                    busyAction !==
                      null
                  }
                >
                  Cancel onboarding
                </Button>
              </Stack>
            )}
          </>
        )}
      </Stack>

      <Dialog
        open={
          revokeOpen
        }
        onClose={() => {
          if (
            busyAction !==
              'revoke'
          ) {
            setRevokeOpen(
              false,
            )
          }
        }}
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          Cancel Microsoft Defender onboarding?
        </DialogTitle>

        <DialogContent dividers>
          <Typography>
            The current one-time onboarding package will become invalid. Microsoft permissions already granted by an administrator are not silently removed by cancelling the Arty enrollment.
          </Typography>
        </DialogContent>

        <DialogActions>
          <Button
            variant="text"
            onClick={() =>
              setRevokeOpen(
                false,
              )
            }
            disabled={
              busyAction ===
                'revoke'
            }
          >
            Keep onboarding
          </Button>

          <Button
            color="error"
            variant="contained"
            onClick={() =>
              void revoke()
            }
            disabled={
              busyAction !==
                null
            }
          >
            {busyAction ===
              'revoke'
              ? 'Cancelling...'
              : 'Cancel onboarding'}
          </Button>
        </DialogActions>
      </Dialog>
    </Paper>
  )
}