import ArtyActionButton from '../../../../components/actions/ArtyActionButton'
import SettingHelp from '../../../../components/settings/SettingHelp'
import { complianceSettingHelp } from '../../models/complianceSettingsHelp'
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
  Card,
  CardContent,
  Chip,
  Divider,
  Paper,
  Skeleton,
  Stack,
  Typography,
} from '@mui/material'

import {
  useNavigate,
  useSearchParams,
} from 'react-router-dom'

import {
  useArtySession,
} from '../../../../auth/ArtySessionContext'

import {
  complianceScopeKey,
} from '../../security/complianceOperationsAccess'

import {
  complianceOperationsRequestScope,
} from '../../security/complianceOperationsSessionScope'

import {
  complianceSettingsConfigurationSummary,
  complianceSettingsSectionDefinition,
  complianceSettingsSectionDefinitions,
  type ComplianceSettingsSectionKey,
} from '../../models/complianceOperationsSettingsWorkspaceModel'

import {
  complianceOperationsSettingsErrorMessage,
  getComplianceOperationsSettingsBundle,
  type ComplianceOperationsSettingsBundle,
  type ComplianceOperationsSettingsSection,
} from '../../../../services/api/complianceOperationsSettings'

import ComplianceOperationsSettingsStructuredEditor from './ComplianceOperationsSettingsStructuredEditor'

function formatDate(
  value: string | null,
) {
  if (!value) {
    return 'Never customized'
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
    new Date(
      value,
    ),
  )
}

function SettingsLoading() {
  return (
    <Stack
      spacing={1.5}
      aria-label="Loading Compliance Operations settings"
    >
      <Skeleton
        variant="rounded"
        height={80}
      />

      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns: {
            xs:
              '1fr',
            md:
              '300px minmax(0,1fr)',
          },
          gap:
            2,
        }}
      >
        <Skeleton
          variant="rounded"
          height={540}
        />

        <Skeleton
          variant="rounded"
          height={540}
        />
      </Box>
    </Stack>
  )
}

function MetadataChip(
  props: Readonly<{
    label: string
  }>,
) {
  return (
    <Chip
      size="small"
      variant="outlined"
      label={
        props.label
      }
    />
  )
}

function SectionSummary(
  props: Readonly<{
    section:
      ComplianceOperationsSettingsSection
  }>,
) {
  const definition =
    complianceSettingsSectionDefinition(
      props.section.sectionKey,
    )

  if (!definition) {
    return null
  }

  const summary =
    complianceSettingsConfigurationSummary(
      definition.key,
      props.section.configuration,
    )

  return (
    <Stack spacing={2}>
      <Stack
        direction={{
          xs:
            'column',
          sm:
            'row',
        }}
        spacing={1.5}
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
            variant="h5"
            component="h2"
            sx={{
              fontWeight:
                800,
            }}
          >
            {definition.label}
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
            sx={{
              mt:
                0.5,
              maxWidth:
                860,
            }}
          >
            {definition.description}
          </Typography>
        </Box>

        <Chip
          label={
            props.section.canManage
              ? 'Manage'
              : 'View only'
          }
          color={
            props.section.canManage
              ? 'primary'
              : 'default'
          }
          variant={
            props.section.canManage
              ? 'filled'
              : 'outlined'
          }
        />
      </Stack>

      <Stack
        direction="row"
        spacing={0.75}
        useFlexGap
        sx={{
          flexWrap:
            'wrap',
        }}
      >
        <MetadataChip
          label={
            `Schema ${props.section.schemaVersion}`
          }
        />

        <MetadataChip
          label={
            props.section.isDefault
              ? 'Default configuration'
              : `Version ${props.section.version}`
          }
        />

        <MetadataChip
          label={
            definition.group
          }
        />
      </Stack>

      <Divider />

      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns: {
            xs:
              '1fr',
            sm:
              'repeat(2,minmax(0,1fr))',
            lg:
              'repeat(3,minmax(0,1fr))',
          },
          gap:
            1.5,
        }}
      >
        {summary.map(
          item => (
            <Card
              key={
                item.label
              }
              variant="outlined"
            >
              <CardContent>
                <Typography
                  variant="overline"
                  color="text.secondary"
                  sx={{
                    fontWeight:
                      700,
                  }}
                >
                  {item.label}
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
                  {item.value}
                </Typography>
              </CardContent>
            </Card>
          ),
        )}
      </Box>

      <Alert
        severity={
          props.section.isDefault
            ? 'info'
            : 'success'
        }
        variant="outlined"
      >
        {props.section.isDefault
          ? 'This section is using the canonical Arty default configuration.'
          : `Last settings update: ${formatDate(
              props.section.updatedAtUtc,
            )}`}
      </Alert>
    </Stack>
  )
}

export default function
  ComplianceOperationsSettingsWorkspacePage() {
  const navigate =
    useNavigate()

  const [
    searchParams,
    setSearchParams,
  ] =
    useSearchParams()

  const {
    context,
    workspaceSessionKey,
  } =
    useArtySession()

  const contextRef =
    useRef(
      context,
    )

  const workspaceSessionKeyRef =
    useRef(
      workspaceSessionKey,
    )

  useEffect(
    () => {
      contextRef.current =
        context

      workspaceSessionKeyRef.current =
        workspaceSessionKey
    },
    [
      context,
      workspaceSessionKey,
    ],
  )

  const readScope =
    useCallback(
      () =>
        complianceOperationsRequestScope(
          contextRef.current,
          workspaceSessionKeyRef.current,
        ),
      [],
    )

  const activeScope =
    useMemo(
      () =>
        complianceOperationsRequestScope(
          context,
          workspaceSessionKey,
        ),
      [
        context,
        workspaceSessionKey,
      ],
    )

  const activeScopeKey =
    activeScope
      ? complianceScopeKey(
          activeScope,
        )
      : null

  const [
    bundleState,
    setBundleState,
  ] =
    useState<{
      scopeKey: string
      value:
        ComplianceOperationsSettingsBundle
    } | null>(
      null,
    )

  const [
    errorState,
    setErrorState,
  ] =
    useState<{
      scopeKey: string
      message: string
    } | null>(
      null,
    )

  const [
    completedScopeKey,
    setCompletedScopeKey,
  ] =
    useState<string | null>(
      null,
    )

  const bundle =
    bundleState?.scopeKey ===
      activeScopeKey
      ? bundleState.value
      : null

  const error =
    errorState?.scopeKey ===
      activeScopeKey
      ? errorState.message
      : null

  const loading =
    Boolean(
      activeScopeKey &&
      completedScopeKey !==
        activeScopeKey,
    )

  useEffect(
    () => {
      if (!activeScopeKey) {
        return
      }

      const controller =
        new AbortController()

      let active =
        true

      void getComplianceOperationsSettingsBundle(
        readScope,
        controller.signal,
      )
        .then(
          value => {
            if (
              active &&
              !controller
                .signal
                .aborted
            ) {
              setBundleState({
                scopeKey:
                  activeScopeKey,

                value,
              })

              setErrorState(
                null,
              )

              setCompletedScopeKey(
                activeScopeKey,
              )
            }
          },
        )
        .catch(
          caught => {
            if (
              active &&
              !controller
                .signal
                .aborted
            ) {
              setErrorState({
                scopeKey:
                  activeScopeKey,

                message:
                  complianceOperationsSettingsErrorMessage(
                    caught,
                  ),
              })

              setCompletedScopeKey(
                activeScopeKey,
              )
            }
          },
        )

      return () => {
        active =
          false

        controller.abort()
      }
    },
    [
      activeScopeKey,
      readScope,
    ],
  )

  const visibleKeys =
    useMemo(
      () =>
        new Set(
          bundle?.sections.map(
            section =>
              section.sectionKey,
          ) ??
          [],
        ),
      [
        bundle,
      ],
    )

  const visibleDefinitions =
    useMemo(
      () =>
        complianceSettingsSectionDefinitions.filter(
          definition =>
            visibleKeys.has(
              definition.key,
            ),
        ),
      [
        visibleKeys,
      ],
    )

  const requestedKey =
    complianceSettingsSectionDefinition(
      searchParams.get(
        'section',
      ),
    )
      ?.key ??
    null

  const selectedKey:
    ComplianceSettingsSectionKey
    | null =
    requestedKey &&
    visibleKeys.has(
      requestedKey,
    )
      ? requestedKey
      : (
          visibleDefinitions[0]
            ?.key ??
          null
        )

  const selectedSection =
    selectedKey
      ? (
          bundle
            ?.sections.find(
              section =>
                section.sectionKey ===
                selectedKey,
            ) ??
          null
        )
      : null

  const selectSection =
    (
      key:
        ComplianceSettingsSectionKey,
    ) => {
      setSearchParams(
        {
          section:
            key,
        },
        {
          replace:
            true,
        },
      )
    }

  return (
    <Box
      component="main"
      aria-label="Compliance Operations settings"
      aria-busy={
        loading
      }
      sx={{
        width:
          '100%',
        maxWidth:
          1800,
        mx:
          'auto',
        px: {
          xs:
            1.5,
          sm:
            2,
          lg:
            3,
          xl:
            4,
        },
        py: {
          xs:
            2,
          md:
            3,
        },
      }}
    >
      <Stack spacing={2.5}>
        <Stack
          direction={{
            xs:
              'column',
            md:
              'row',
          }}
          spacing={2}
          sx={{
            justifyContent:
              'space-between',
            alignItems: {
              xs:
                'flex-start',
              md:
                'center',
            },
          }}
        >
          <Box>
            <Typography
              variant="h4"
              component="h1"
              sx={{
                fontWeight:
                  800,
              }}
            >
              Compliance Operations Settings
            </Typography>

            <Typography
              variant="body1"
              color="text.secondary"
              sx={{
                mt:
                  0.5,
                maxWidth:
                  920,
              }}
            >
              Govern operational ownership, scheduled reviews, alerting, inventory automation, assessment integration, and source behavior for the active Compliance Operations target.
            </Typography>
          </Box>

          <Stack
            direction="row"
            spacing={1}
            useFlexGap
            sx={{
              flexWrap:
                'wrap',
            }}
          >
            {context
              ?.targetOrganizationName && (
              <Chip
                label={
                  context
                    .targetOrganizationName
                }
                variant="outlined"
              />
            )}

            {activeScope && (
              <Chip
                label={
                  activeScope.target.kind ===
                    'ProviderSelf'
                    ? 'Provider self'
                    : (
                        context
                          ?.accessPath ===
                          'ProviderDelegated'
                          ? 'Provider delegated'
                          : 'Organization'
                      )
                }
                color="primary"
                variant="outlined"
              />
            )}
            <ArtyActionButton intent="back" onClick={() => navigate('/compliance')}>
              Back to Compliance Operations
            </ArtyActionButton>
          </Stack>
        </Stack>

        <Paper
          component="nav"
          aria-label="Compliance Operations workspace navigation"
          variant="outlined"
          sx={{
            position:
              'sticky',
            top:
              72,
            zIndex:
              5,
            px:
              1,
            py:
              1,
            bgcolor:
              'background.paper',
          }}
        >
          <Stack
            direction="row"
            spacing={1}
            useFlexGap
            sx={{
              flexWrap:
                'wrap',
              '& > .MuiButton-root': {
                minHeight:
                  40,
              },
            }}
          >
            <ArtyActionButton intent="navigate"
              onClick={() =>
                navigate(
                  '/compliance',
                )
              }
            >
              Overview
            </ArtyActionButton>

            <ArtyActionButton intent="navigate"
              onClick={() =>
                navigate(
                  '/compliance/inventory',
                )
              }
            >
              Asset Inventory
            </ArtyActionButton>

            <ArtyActionButton intent="navigate"
              onClick={() =>
                navigate(
                  '/compliance/change-reviews',
                )
              }
            >
              Change Review Center
            </ArtyActionButton>

            <ArtyActionButton intent="navigate"
              onClick={() =>
                navigate(
                  '/compliance/scheduled-reviews',
                )
              }
            >
              Scheduled Review Center
            </ArtyActionButton>

          </Stack>
        </Paper>

        {!activeScopeKey && (
          <Alert
            severity="warning"
            variant="outlined"
          >
            Compliance Operations Settings is unavailable for the current workspace access path.
          </Alert>
        )}

        {error && (
          <Alert
            severity="error"
            variant="outlined"
          >
            {error}
          </Alert>
        )}

        {loading && (
          <SettingsLoading />
        )}

        {bundle &&
          bundle.sections.length ===
            0 && (
          <Alert
            severity="info"
            variant="outlined"
          >
            No Compliance Operations settings sections are included in the current permission set.
          </Alert>
        )}

        {bundle &&
          bundle.sections.length >
            0 && (
          <Box
            sx={{
              display:
                'grid',
              gridTemplateColumns: {
                xs:
                  '1fr',
                lg:
                  '310px minmax(0,1fr)',
              },
              gap:
                2,
              alignItems:
                'start',
            }}
          >
            <Paper
              variant="outlined"
              component="nav"
              aria-label="Compliance Operations settings sections"
              tabIndex={0}
              sx={{
                p:
                  1,
                maxWidth:
                  '100%',
                overflowX: {
                  xs:
                    'auto',
                  lg:
                    'visible',
                },
                position: {
                  xs:
                    'static',
                  lg:
                    'sticky',
                },
                top: {
                  lg:
                    142,
                },
              }}
            >
              <Stack
                direction={{
                  xs:
                    'row',
                  lg:
                    'column',
                }}
                spacing={0.5}
                sx={{
                  minWidth: {
                    xs:
                      'max-content',
                    lg:
                      'auto',
                  },
                }}
              >
                {visibleDefinitions.map(
                  definition => (
                    <ArtyActionButton intent="navigate"
                      key={
                        definition.key
                      }
                      onClick={() =>
                        selectSection(
                          definition.key,
                        )
                      }
                      variant={
                        selectedKey ===
                          definition.key
                          ? 'contained'
                          : 'text'
                      }
                      aria-current={
                        selectedKey ===
                          definition.key
                          ? 'page'
                          : undefined
                      }
                      sx={{
                        justifyContent:
                          'flex-start',
                        textAlign:
                          'left',
                        minHeight:
                          42,
                        minWidth: {
                          xs:
                            220,
                          lg:
                            0,
                        },
                        flexShrink:
                          0,
                      }}
                    >
                      {definition.label}
                    </ArtyActionButton>
                  ),
                )}
              </Stack>
            </Paper>

            <Paper
              variant="outlined"
              component="section"
              aria-label="Compliance Operations settings section"
              sx={{
                p: {
                  xs:
                    2,
                  md:
                    2.5,
                },
                minWidth:
                  0,
              }}
            >
              {selectedKey && (
                <Stack direction="row" spacing={1} sx={{ alignItems: 'center', mb: 2 }}>
                  <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>Settings information</Typography>
                  <SettingHelp metadata={complianceSettingHelp(selectedKey)} />
                </Stack>
              )}
              {/* STEP240LDCB2_STRUCTURED_EDITOR */}
              {selectedSection && (
                selectedSection.canManage ? (
                  <ComplianceOperationsSettingsStructuredEditor
                    key={`${bundle!.targetKind}:${bundle!.targetId}:${selectedSection.sectionKey}:${selectedSection.version}:${selectedSection.concurrencyToken ?? 'default'}`}
                    targetKind={bundle!.targetKind}
                    targetId={bundle!.targetId}
                    section={selectedSection}
                  />
                ) : (
                  <SectionSummary
                    section={selectedSection}
                  />
                )
              )}
            </Paper>
          </Box>
        )}
      </Stack>
    </Box>
  )
}
