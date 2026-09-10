import {
  useCallback,
  useEffect,
  useMemo,
  useState,
} from 'react'

import ExpandMoreRoundedIcon from '@mui/icons-material/ExpandMoreRounded'
import RefreshRoundedIcon from '@mui/icons-material/RefreshRounded'

import {
  Accordion,
  AccordionDetails,
  AccordionSummary,
  Alert,
  Box,
  Button,
  Chip,
  CircularProgress,
  MenuItem,
  Paper,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import {
  getOrganizationArtifactHistory,
} from '../../../../services/api/organizationArtifacts'

import type {
  OrganizationArtifactHistoryItem,
  OrganizationArtifactLibraryItem,
} from '../../../../services/api/organizationArtifacts'

type Props = {
  organizationId: string
  artifact:
    OrganizationArtifactLibraryItem
}

function formatDate(
  value: string,
) {
  const parsed =
    new Date(
      value,
    )

  return Number.isNaN(
    parsed.getTime(),
  )
    ? value
    : parsed.toLocaleString()
}

function technicalDetails(
  value: string,
) {
  try {
    return JSON.stringify(
      JSON.parse(
        value,
      ),
      null,
      2,
    )
  } catch {
    return value
  }
}

export default function ArtifactHumanReadableHistoryWorkspace(
  props: Props,
) {
  const [
    history,
    setHistory,
  ] =
    useState<
      OrganizationArtifactHistoryItem[]
    >([])

  const [
    loading,
    setLoading,
  ] =
    useState(false)

  const [
    error,
    setError,
  ] =
    useState<
      string | null
    >(null)

  const [
    search,
    setSearch,
  ] =
    useState('')

  const [
    activityType,
    setActivityType,
  ] =
    useState('')

  const [
    actor,
    setActor,
  ] =
    useState('')

  const [
    fromDate,
    setFromDate,
  ] =
    useState('')

  const [
    toDate,
    setToDate,
  ] =
    useState('')

  const load =
    useCallback(
      async (
        signal?: AbortSignal,
      ) => {
        setLoading(true)
        setError(null)

        try {
          const rows =
            await getOrganizationArtifactHistory(
              props.organizationId,
              props.artifact
                .artifactId,
              signal,
            )

          if (
            signal?.aborted
          ) {
            return
          }

          setHistory(
            rows,
          )
        } catch (caught) {
          if (
            signal?.aborted
          ) {
            return
          }

          setHistory([])

          setError(
            caught instanceof
              Error
              ? caught.message
              : 'Unable to load Artifact History.',
          )
        } finally {
          if (
            !signal?.aborted
          ) {
            setLoading(false)
          }
        }
      },
      [
        props.artifact
          .artifactId,
        props.organizationId,
      ],
    )

  useEffect(
    () => {
      const controller =
        new AbortController()

      const timer =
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
          timer,
        )

        controller.abort()
      }
    },
    [
      load,
    ],
  )

  const activityTypes =
    useMemo(
      () =>
        Array.from(
          new Set(
            history.map(
              item =>
                item.activityType,
            ),
          ),
        ).sort(
          (left, right) =>
            left.localeCompare(
              right,
            ),
        ),
      [
        history,
      ],
    )

  const actors =
    useMemo(
      () =>
        Array.from(
          new Map(
            history.map(
              item => [
                item.userId,
                item.actorDisplayName ??
                  item.userId,
              ],
            ),
          ).entries(),
        ).sort(
          (
            [, left],
            [, right],
          ) =>
            left.localeCompare(
              right,
            ),
        ),
      [
        history,
      ],
    )

  const filtered =
    useMemo(
      () => {
        const normalizedSearch =
          search
            .trim()
            .toLocaleLowerCase()

        const from =
          fromDate
            ? new Date(
                `${fromDate}T00:00:00`,
              )
            : null

        const to =
          toDate
            ? new Date(
                `${toDate}T23:59:59.999`,
              )
            : null

        return history.filter(
          item => {
            if (
              activityType &&
              item.activityType !==
                activityType
            ) {
              return false
            }

            if (
              actor &&
              item.userId !==
                actor
            ) {
              return false
            }

            const occurred =
              new Date(
                item.occurredAtUtc,
              )

            if (
              from &&
              occurred <
                from
            ) {
              return false
            }

            if (
              to &&
              occurred >
                to
            ) {
              return false
            }

            if (
              normalizedSearch &&
              ![
                item.action,
                item.details,
                item.activityType,
                item.actorDisplayName ??
                  '',
                item.source,
                item.designation ??
                  '',
              ]
                .join(' ')
                .toLocaleLowerCase()
                .includes(
                  normalizedSearch,
                )
            ) {
              return false
            }

            return true
          },
        )
      },
      [
        activityType,
        actor,
        fromDate,
        history,
        search,
        toDate,
      ],
    )

  return (
    <Stack
      spacing={2}
      data-testid="artifact-human-readable-history"
    >
      <Paper
        variant="outlined"
        sx={{
          p:
            2.5,
          borderRadius:
            3,
        }}
      >
        <Stack
          direction={{
            xs:
              'column',
            md:
              'row',
          }}
          spacing={2}
          sx={{
            alignItems: {
              xs:
                'stretch',
              md:
                'center',
            },
            justifyContent:
              'space-between',
          }}
        >
          <Box>
            <Typography
              variant="h5"
              sx={{
                fontWeight:
                  800,
              }}
            >
              Artifact History
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
              sx={{
                mt:
                  0.5,
              }}
            >
              User-readable Artifact activity with the underlying audit metadata available only when Technical Details is expanded.
            </Typography>
          </Box>

          <Button
            variant="outlined"
            startIcon={
              loading
                ? (
                    <CircularProgress
                      size={16}
                    />
                  )
                : (
                    <RefreshRoundedIcon />
                  )
            }
            disabled={
              loading
            }
            onClick={() =>
              void load()
            }
          >
            Refresh History
          </Button>
        </Stack>

        <Box
          sx={{
            display:
              'grid',
            gridTemplateColumns: {
              xs:
                '1fr',
              md:
                'minmax(220px,2fr) repeat(2,minmax(160px,1fr)) repeat(2,minmax(150px,1fr))',
            },
            gap:
              1.5,
            mt:
              2.5,
          }}
        >
          <TextField
            label="Search History"
            value={
              search
            }
            onChange={
              event =>
                setSearch(
                  event.target.value,
                )
            }
          />

          <TextField
            select
            label="Activity Type"
            value={
              activityType
            }
            onChange={
              event =>
                setActivityType(
                  event.target.value,
                )
            }
          >
            <MenuItem value="">
              All Activity
            </MenuItem>

            {activityTypes.map(
              value => (
                <MenuItem
                  key={
                    value
                  }
                  value={
                    value
                  }
                >
                  {value}
                </MenuItem>
              ),
            )}
          </TextField>

          <TextField
            select
            label="Actor"
            value={
              actor
            }
            onChange={
              event =>
                setActor(
                  event.target.value,
                )
            }
          >
            <MenuItem value="">
              All Actors
            </MenuItem>

            {actors.map(
              ([
                id,
                name,
              ]) => (
                <MenuItem
                  key={
                    id
                  }
                  value={
                    id
                  }
                >
                  {name}
                </MenuItem>
              ),
            )}
          </TextField>

          <TextField
            type="date"
            label="From"
            value={
              fromDate
            }
            slotProps={{
              inputLabel: {
                shrink:
                  true,
              },
            }}
            onChange={
              event =>
                setFromDate(
                  event.target.value,
                )
            }
          />

          <TextField
            type="date"
            label="To"
            value={
              toDate
            }
            slotProps={{
              inputLabel: {
                shrink:
                  true,
              },
            }}
            onChange={
              event =>
                setToDate(
                  event.target.value,
                )
            }
          />
        </Box>
      </Paper>

      {error && (
        <Alert severity="error">
          {error}
        </Alert>
      )}

      {!loading &&
        !error &&
        filtered.length ===
          0 && (
        <Alert
          severity="info"
          variant="outlined"
        >
          No Artifact activity matches the current History filters.
        </Alert>
      )}

      {filtered.map(
        item => (
          <Paper
            key={
              item.eventId
            }
            variant="outlined"
            sx={{
              p:
                2.25,
              borderRadius:
                3,
            }}
          >
            <Stack spacing={1.5}>
              <Stack
                direction={{
                  xs:
                    'column',
                  sm:
                    'row',
                }}
                spacing={1}
                useFlexGap
                sx={{
                  alignItems: {
                    xs:
                      'flex-start',
                    sm:
                      'center',
                  },
                  justifyContent:
                    'space-between',
                  flexWrap:
                    'wrap',
                }}
              >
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
                    sx={{
                      fontWeight:
                        800,
                    }}
                  >
                    {item.action}
                  </Typography>

                  <Chip
                    size="small"
                    variant="outlined"
                    label={
                      item.activityType
                    }
                  />

                  {item.publicationVersionNumber !==
                    null && (
                    <Chip
                      size="small"
                      label={
                        `v${item.publicationVersionNumber}`
                      }
                    />
                  )}
                </Stack>

                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  {formatDate(
                    item.occurredAtUtc,
                  )}
                </Typography>
              </Stack>

              <Typography variant="body1">
                {item.details}
              </Typography>

              <Stack
                direction="row"
                spacing={1.5}
                useFlexGap
                sx={{
                  flexWrap:
                    'wrap',
                }}
              >
                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  Actor: {
                    item.actorDisplayName ??
                    item.userId
                  }
                </Typography>

                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  Source: {item.source}
                </Typography>

                {item.designation && (
                  <Typography
                    variant="body2"
                    color="text.secondary"
                  >
                    Role: {item.designation}
                  </Typography>
                )}
              </Stack>

              <Accordion
                disableGutters
                elevation={0}
                sx={{
                  border:
                    1,
                  borderColor:
                    'divider',
                  borderRadius:
                    2,
                  '&::before': {
                    display:
                      'none',
                  },
                }}
              >
                <AccordionSummary
                  expandIcon={
                    <ExpandMoreRoundedIcon />
                  }
                >
                  <Typography
                    variant="body2"
                    sx={{
                      fontWeight:
                        700,
                    }}
                  >
                    Technical Details
                  </Typography>
                </AccordionSummary>

                <AccordionDetails>
                  <Box
                    component="pre"
                    sx={{
                      m:
                        0,
                      fontFamily:
                        'monospace',
                      fontSize:
                        '0.8rem',
                      whiteSpace:
                        'pre-wrap',
                      overflowWrap:
                        'anywhere',
                    }}
                  >
                    {technicalDetails(
                      item.technicalDetailsJson,
                    )}
                  </Box>
                </AccordionDetails>
              </Accordion>
            </Stack>
          </Paper>
        ),
      )}
    </Stack>
  )
}
