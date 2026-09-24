import { useComplianceWorkspace } from '../../context/ComplianceOperationsWorkspaceContext'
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
  Card,
  CardContent,
  Chip,
  Skeleton,
  Stack,
  Typography,
} from '@mui/material'

import {
  useNavigate,
  useParams,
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
  buildComplianceInventoryDetailPath,
  complianceInventoryDetailDefinition,
  complianceInventoryDetailVisible,
  complianceInventoryReturnPath,
  isComplianceInventoryDetailArea,
  validComplianceInventoryRecordId,
  type ComplianceInventoryDetailArea,
} from '../../models/complianceOperationsInventoryDetailModel'

import {
  getComplianceOperationsInventoryDetail,
  type ComplianceOperationsInventoryDetailResponse,
} from '../../../../services/api/complianceOperationsInventoryDetail'

import ComplianceOperationsInventoryDetailPanels
  from './ComplianceOperationsInventoryDetailPanels'

import ComplianceOperationsInventoryGovernanceActions
  from './ComplianceOperationsInventoryGovernanceActions'

import {
  retainComplianceInventoryDetail,
} from '../../models/complianceOperationsInventoryDetailSessionModel'

function displayDate(
  value: string | null,
) {
  if (
    !value ||
    !Number.isFinite(
      Date.parse(
        value,
      ),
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
    new Date(
      value,
    ),
  )
}

function DetailSkeleton() {
  return (
    <Stack
      spacing={1.5}
      aria-label="Loading inventory detail"
    >
      <Skeleton
        variant="rounded"
        height={116}
      />

      <Skeleton
        variant="rounded"
        height={280}
      />
    </Stack>
  )
}

export default function
  ComplianceOperationsInventoryDetailWorkspacePage() {
  const {
    refreshVersion:
      workspaceRefreshVersion,
  } =
    useComplianceWorkspace()
  const navigate =
    useNavigate()

  const {
    area:
      routeArea,
    recordId:
      routeRecordId,
  } =
    useParams<{
      area: string
      recordId: string
    }>()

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

  const area =
    isComplianceInventoryDetailArea(
      routeArea,
    )
      ? routeArea
      : null

  const recordId =
    validComplianceInventoryRecordId(
      routeRecordId,
    )
      ? routeRecordId
      : null

  const definition =
    area
      ? complianceInventoryDetailDefinition(
          area,
        )
      : null

  const requestedTab =
    searchParams.get(
      'tab',
    )

  const activeTab =
    definition?.tabs.some(
      tab =>
        tab.key ===
        requestedTab,
    )
      ? requestedTab!
      : 'overview'

  const areaAuthorized =
    Boolean(
      activeScope &&
      area &&
      complianceInventoryDetailVisible(
        activeScope.permissions,
        area,
      ),
    )

  const [
    refreshVersion,
    setRefreshVersion,
  ] =
    useState(
      0,
    )

  // STEP240OBR33CR2A_STABLE_DETAIL_RESOURCE
  const resourceKey =
    activeScopeKey &&
    area &&
    recordId &&
    areaAuthorized
      ? [
          activeScopeKey,
          area,
          recordId.toLowerCase(),
        ].join('|')
      : null

  const requestKey =
    resourceKey
      ? [
          resourceKey,
          refreshVersion,
          workspaceRefreshVersion,
        ].join('|')
      : null

  const [
    resultState,
    setResultState,
  ] =
    useState<{
      key: string
      resourceKey: string
      value:
        ComplianceOperationsInventoryDetailResponse
    } | null>(
      null,
    )

  const [
    errorState,
    setErrorState,
  ] =
    useState<{
      key: string
      message: string
    } | null>(
      null,
    )

  const [
    completedKey,
    setCompletedKey,
  ] =
    useState<string | null>(
      null,
    )

  const result =
    retainComplianceInventoryDetail(
      resultState,
      resourceKey,
      requestKey,
      completedKey,
    )

  const error =
    errorState?.key ===
      requestKey
      ? errorState.message
      : null

  const loading =
    Boolean(
      requestKey &&
      completedKey !==
        requestKey,
    )

  useEffect(
    () => {
      if (
        !requestKey ||
        !resourceKey ||
        !area ||
        !recordId
      ) {
        return
      }

      const controller =
        new AbortController()

      let active =
        true

      void getComplianceOperationsInventoryDetail(
        readScope,
        area,
        recordId,
        controller.signal,
      )
        .then(
          value => {
            if (
              active &&
              !controller.signal.aborted
            ) {
              setResultState({
                key:
                  requestKey,
                resourceKey,
                value,
              })

              setErrorState(
                null,
              )

              setCompletedKey(
                requestKey,
              )
            }
          },
        )
        .catch(
          caught => {
            if (
              active &&
              !controller.signal.aborted
            ) {
              setErrorState({
                key:
                  requestKey,
                message:
                  caught instanceof
                    Error
                    ? caught.message
                    : 'Inventory detail could not be loaded.',
              })

              setCompletedKey(
                requestKey,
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
      area,
      readScope,
      recordId,
      requestKey,
      resourceKey,
      refreshVersion,
    ],
  )

  const returnPath =
    area
      ? complianceInventoryReturnPath(
          area,
          searchParams.get(
            'from',
          ),
        )
      : '/compliance/inventory'

  const changeTab =
    useCallback(
      (
        tab:
          string,
      ) => {
        if (
          !definition?.tabs.some(
            value =>
              value.key ===
              tab,
          )
        ) {
          return
        }

        const next =
          new URLSearchParams(
            searchParams,
          )

        if (
          tab ===
          'overview'
        ) {
          next.delete(
            'tab',
          )
        }
        else {
          next.set(
            'tab',
            tab,
          )
        }

        setSearchParams(
          next,
          {
            replace:
              true,
          },
        )
      },
      [
        definition,
        searchParams,
        setSearchParams,
      ],
    )

  const openInventoryRecord =
    useCallback(
      (
        targetArea:
          ComplianceInventoryDetailArea,
        targetRecordId:
          string,
      ) => {
        navigate(
          buildComplianceInventoryDetailPath(
            targetArea,
            targetRecordId,
            searchParams.get(
              'from',
            ),
          ),
        )
      },
      [
        navigate,
        searchParams,
      ],
    )

  return (
    <Box
      component="main"
      aria-label="Asset Inventory record detail"
      aria-busy={
        loading
      }
      sx={{
        width:
          '100%',
        maxWidth:
          1900,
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
      <Stack
        spacing={2}
      >
        <Stack
          direction={{
            xs:
              'column',
            md:
              'row',
          }}
          spacing={1.5}
          sx={{
            alignItems: {
              xs:
                'flex-start',
              md:
                'center',
            },
            justifyContent:
              'space-between',
          }}
        >
          <Box>
            <Typography
              variant="overline"
              color="text.secondary"
            >
              Asset Inventory
              {
                definition
                  ? ` / ${definition.label}`
                  : ''
              }
            </Typography>

            <Typography
              variant="h4"
              component="h1"
              sx={{
                fontWeight:
                  800,
              }}
            >
              {
                result
                  ?.summary
                  .title ??
                definition
                  ?.label ??
                'Inventory Detail'
              }
            </Typography>

            {result
              ?.summary
              .subtitle && (
              <Typography
                variant="body1"
                color="text.secondary"
                sx={{
                  mt:
                    0.5,
                }}
              >
                {
                  result
                    .summary
                    .subtitle
                }
              </Typography>
            )}
          </Box>

          <Stack
            direction="row"
            spacing={1}
            useFlexGap
            sx={{
              flexWrap:
                'wrap',
              width: {
                xs:
                  '100%',
                md:
                  'auto',
              },
              justifyContent: {
                xs:
                  'flex-start',
                md:
                  'flex-end',
              },
            }}
          >
            {result && (
              <ComplianceOperationsInventoryGovernanceActions
                key={resourceKey}
                detail={
                  result
                }
                readScope={
                  readScope
                }
                onMutated={() =>
                  setRefreshVersion(
                    value =>
                      value +
                      1,
                  )
                }
              />
            )}

            <Button
              variant="outlined"
              onClick={() =>
                navigate(
                  returnPath,
                )
              }
            >
              Back to Asset Inventory
            </Button>
          </Stack>
        </Stack>

        {context
          ?.targetOrganizationName && (
          <Stack
            direction="row"
            spacing={1}
            useFlexGap
            sx={{
              flexWrap:
                'wrap',
            }}
          >
            <Chip
              label={
                context
                  .targetOrganizationName
              }
              variant="outlined"
            />

            {activeScope && (
              <Chip
                label={
                  activeScope
                    .target
                    .kind ===
                    'ProviderSelf'
                    ? 'Provider self'
                    : (
                        context
                          .accessPath ===
                          'ProviderDelegated'
                          ? 'Provider delegated'
                          : 'Organization'
                      )
                }
                color="primary"
                variant="outlined"
              />
            )}
          </Stack>
        )}

        {(
          !area ||
          !recordId
        ) && (
          <Alert
            severity="error"
            variant="outlined"
          >
            The requested Asset Inventory detail route is invalid.
          </Alert>
        )}

        {area &&
          recordId &&
          !activeScopeKey && (
          <Alert
            severity="warning"
            variant="outlined"
          >
            Inventory detail is unavailable for the current workspace access path.
          </Alert>
        )}

        {area &&
          recordId &&
          activeScopeKey &&
          !areaAuthorized && (
          <Alert
            severity="info"
            variant="outlined"
          >
            The current security context does not include {definition?.label} inventory access.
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
          <DetailSkeleton />
        )}

        {result && (
          <>
            <Box
              sx={{
                display:
                  'grid',
                gridTemplateColumns: {
                  xs:
                    '1fr',
                  sm:
                    'repeat(2,minmax(0,1fr))',
                  xl:
                    'repeat(4,minmax(0,1fr))',
                },
                gap:
                  1.5,
              }}
            >
              <Card
                variant="outlined"
              >
                <CardContent>
                  <Typography
                    variant="overline"
                    color="text.secondary"
                  >
                    Record Type
                  </Typography>

                  <Typography
                    variant="h6"
                    sx={{
                      fontWeight:
                        800,
                    }}
                  >
                    {
                      definition
                        ?.label
                    }
                  </Typography>
                </CardContent>
              </Card>

              <Card
                variant="outlined"
              >
                <CardContent>
                  <Typography
                    variant="overline"
                    color="text.secondary"
                  >
                    Status
                  </Typography>

                  <Typography
                    variant="h6"
                    sx={{
                      fontWeight:
                        800,
                    }}
                  >
                    {
                      result
                        .summary
                        .status ??
                      'Not available'
                    }
                  </Typography>
                </CardContent>
              </Card>

              <Card
                variant="outlined"
              >
                <CardContent>
                  <Typography
                    variant="overline"
                    color="text.secondary"
                  >
                    Classification
                  </Typography>

                  <Typography
                    variant="h6"
                    sx={{
                      fontWeight:
                        800,
                    }}
                  >
                    {
                      result
                        .summary
                        .classification ??
                      'Not applicable'
                    }
                  </Typography>
                </CardContent>
              </Card>

              <Card
                variant="outlined"
              >
                <CardContent>
                  <Typography
                    variant="overline"
                    color="text.secondary"
                  >
                    Last Observed
                  </Typography>

                  <Typography
                    variant="body1"
                    sx={{
                      mt:
                        0.5,
                      fontWeight:
                        700,
                    }}
                  >
                    {
                      displayDate(
                        result
                          .summary
                          .lastObservedAtUtc,
                      )
                    }
                  </Typography>
                </CardContent>
              </Card>
            </Box>

            <ComplianceOperationsInventoryDetailPanels
              detail={
                result
              }
              activeTab={
                activeTab
              }
              onTabChange={
                changeTab
              }
              onOpenInventoryRecord={
                openInventoryRecord
              }
            />
          </>
        )}
      </Stack>
    </Box>
  )
}
