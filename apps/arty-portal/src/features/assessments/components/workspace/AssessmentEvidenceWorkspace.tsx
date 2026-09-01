import {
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
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  MenuItem,
  Stack,
  Tab,
  Tabs,
  TextField,
  Typography,
} from '@mui/material'

import {
  getArtifactLifecycle,
  listArtifacts,
  type Artifact,
  type ArtifactLifecycle,
} from '../../../../services/api/artifacts'

import {
  getAssessmentEvidenceQaPolicy,
  listEvidenceReuses,
} from '../../../../services/api/evidence'

import {
  linkArtifactToEvidenceRequest,
  listArtifactEvidenceRequests,
  type ArtifactEvidenceRequestRecord,
} from '../../../../services/api/artifactEvidenceRequests'

import {
  linkOrganizationArtifactToAssessment,
  listOrganizationArtifacts,
  type OrganizationArtifactLibraryItem,
} from '../../../../services/api/organizationArtifacts'

import {
  assessmentArtifactAddMethods,
  assessmentArtifactEvidenceViews,
  type AssessmentArtifactAddMethod,
  type AssessmentArtifactEvidenceView,
} from '../../models/assessmentArtifactEvidenceModel'

import {
  assessmentArtifactAcquisitionRoutes,
  createAssessmentArtifactAcquisitionRoute,
} from '../../models/assessmentArtifactAcquisitionCommands'

interface Props {
  organizationId: string
  assessmentId: string
  initialArtifactId?: string | null
}

const requestStatusOptions = [
  'All',
  'Open',
  'Assigned',
  'In Progress',
  'Evidence Submitted',
  'Under Review',
  'Update Requested',
  'Accepted',
  'Cancelled',
  'Not Applicable',
] as const

function formatDate(
  value?: string | null,
) {
  if (!value) {
    return 'Not set'
  }

  const date =
    new Date(
      value,
    )

  if (
    Number.isNaN(
      date.getTime(),
    )
  ) {
    return value
  }

  return date.toLocaleDateString()
}

function isTerminalRequest(
  status: string,
) {
  return (
    status ===
      'Accepted' ||
    status ===
      'Cancelled' ||
    status ===
      'Not Applicable'
  )
}

function SummaryCard({
  label,
  value,
  detail,
}: {
  label: string
  value: number | string
  detail?: string
}) {
  return (
    <Card
      variant="outlined"
      sx={{
        height:
          '100%',
      }}
    >
      <CardContent>
        <Typography
          variant="caption"
          color="text.secondary"
          sx={{
            fontWeight:
              650,
          }}
        >
          {label}
        </Typography>

        <Typography
          variant="h5"
          sx={{
            mt:
              0.5,
            fontWeight:
              750,
          }}
        >
          {value}
        </Typography>

        {detail && (
          <Typography
            variant="body2"
            color="text.secondary"
            sx={{
              mt:
                0.5,
            }}
          >
            {detail}
          </Typography>
        )}
      </CardContent>
    </Card>
  )
}

export default function AssessmentEvidenceWorkspace({
  organizationId,
  assessmentId,
  initialArtifactId,
}: Props) {
  const [
    selectedAcquisitionRoute,
    setSelectedAcquisitionRoute,
  ] =
    useState<string | null>(
      null,
    )
  const [
    activeView,
    setActiveView,
  ] =
    useState<
      AssessmentArtifactEvidenceView
    >(
      'overview',
    )

  const [
    artifacts,
    setArtifacts,
  ] =
    useState<
      Artifact[]
    >(
      [],
    )

  const [
    evidenceRequests,
    setEvidenceRequests,
  ] =
    useState<
      ArtifactEvidenceRequestRecord[]
    >(
      [],
    )

  const [
    totalEvidenceRequests,
    setTotalEvidenceRequests,
  ] =
    useState(
      0,
    )

  const [
    activeEvidenceRequestCount,
    setActiveEvidenceRequestCount,
  ] =
    useState(
      0,
    )

  const [
    selectedArtifact,
    setSelectedArtifact,
  ] =
    useState<
      Artifact | null
    >(
      null,
    )

  const [
    lifecycle,
    setLifecycle,
  ] =
    useState<
      ArtifactLifecycle | null
    >(
      null,
    )

  const [
    qaRequired,
    setQaRequired,
  ] =
    useState(
      false,
    )

  const [
    reuseCount,
    setReuseCount,
  ] =
    useState(
      0,
    )

  const [
    search,
    setSearch,
  ] =
    useState(
      '',
    )

  const [
    requestStatus,
    setRequestStatus,
  ] =
    useState<
      typeof requestStatusOptions[number]
    >(
      'All',
    )

  const [
    loading,
    setLoading,
  ] =
    useState(
      true,
    )

  const [
    error,
    setError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    success,
    setSuccess,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    workflowNotice,
    setWorkflowNotice,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    addOpen,
    setAddOpen,
  ] =
    useState(
      false,
    )

  const [
    existingOpen,
    setExistingOpen,
  ] =
    useState(
      false,
    )

  const [
    organizationArtifacts,
    setOrganizationArtifacts,
  ] =
    useState<
      OrganizationArtifactLibraryItem[]
    >(
      [],
    )

  const [
    organizationArtifactSearch,
    setOrganizationArtifactSearch,
  ] =
    useState(
      '',
    )

  const [
    selectedOrganizationArtifactId,
    setSelectedOrganizationArtifactId,
  ] =
    useState(
      '',
    )

  const [
    organizationArtifactLoading,
    setOrganizationArtifactLoading,
  ] =
    useState(
      false,
    )

  const [
    organizationArtifactError,
    setOrganizationArtifactError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const [
    responseOpen,
    setResponseOpen,
  ] =
    useState(
      false,
    )

  const [
    responseRequest,
    setResponseRequest,
  ] =
    useState<
      ArtifactEvidenceRequestRecord | null
    >(
      null,
    )

  const [
    responseArtifactId,
    setResponseArtifactId,
  ] =
    useState(
      '',
    )

  const [
    mutationBusy,
    setMutationBusy,
  ] =
    useState(
      false,
    )

  const appliedInitialArtifactIdRef =
    useRef<
      string | null
    >(
      null,
    )

  useEffect(
    () => {
      let active =
        true

      Promise.all([
        listArtifacts(
          organizationId,
          assessmentId,
        ),
        listArtifactEvidenceRequests(
          organizationId,
          assessmentId,
          {
            page:
              1,
            pageSize:
              100,
          },
        ),
        listArtifactEvidenceRequests(
          organizationId,
          assessmentId,
          {
            statuses: [
              'Open',
              'Assigned',
              'In Progress',
              'Evidence Submitted',
              'Under Review',
              'Update Requested',
            ],
            page:
              1,
            pageSize:
              1,
          },
        ),
        getAssessmentEvidenceQaPolicy(
          organizationId,
          assessmentId,
        ),
        listEvidenceReuses(
          organizationId,
          assessmentId,
        ),
      ])
        .then(
          ([
            artifactResult,
            requestResult,
            activeRequestResult,
            policyResult,
            reuseResult,
          ]) => {
            if (!active) {
              return
            }

            setArtifacts(
              artifactResult ??
                [],
            )

            setEvidenceRequests(
              requestResult.items ??
                [],
            )

            setTotalEvidenceRequests(
              requestResult.totalCount ??
                0,
            )

            setActiveEvidenceRequestCount(
              activeRequestResult.totalCount ??
                0,
            )

            setQaRequired(
              Boolean(
                policyResult
                  ?.requireQaApproval,
              ),
            )

            setReuseCount(
              Array.isArray(
                reuseResult,
              )
                ? reuseResult.length
                : 0,
            )

            setError(
              null,
            )
          },
        )
        .catch(
          () => {
            if (active) {
              setError(
                'Artifact and Evidence Request data could not be loaded for the current Assessment context.',
              )
            }
          },
        )
        .finally(
          () => {
            if (active) {
              setLoading(
                false,
              )
            }
          },
        )

      return () => {
        active =
          false
      }
    },
    [
      organizationId,
      assessmentId,
    ],
  )

  /*
   * Assessment record focus remains exact and one-time.
   * Missing or unauthorized Artifact IDs fail closed to no selection.
   */
  useEffect(
    () => {
      if (
        !initialArtifactId ||
        loading ||
        appliedInitialArtifactIdRef.current ===
          initialArtifactId
      ) {
        return
      }

      appliedInitialArtifactIdRef.current =
        initialArtifactId

      setSelectedArtifact(
        artifacts.find(
          artifact =>
            artifact.id ===
            initialArtifactId,
        ) ??
          null,
      )

      setActiveView(
        'artifacts',
      )
    },
    [
      artifacts,
      initialArtifactId,
      loading,
    ],
  )

  useEffect(
    () => {
      if (!selectedArtifact) {
        return
      }

      let active =
        true

      getArtifactLifecycle(
        organizationId,
        assessmentId,
        selectedArtifact.id,
      )
        .then(
          result => {
            if (active) {
              setLifecycle(
                result,
              )
            }
          },
        )
        .catch(
          () => {
            if (active) {
              setLifecycle(
                null,
              )
            }
          },
        )

      return () => {
        active =
          false
      }
    },
    [
      organizationId,
      assessmentId,
      selectedArtifact,
    ],
  )

  const artifactLifecycleVisibility =
    lifecycle
      ? {
          status:
            lifecycle.status,
          currentVersion:
            lifecycle.currentVersion,
          finalizedVersion:
            lifecycle.currentFinalizedVersion,
        }
      : null
  const assessmentEvidenceReadinessRollup =
    {
      domainCount:
        0,

      controlCount:
        0,

      objectiveCount:
        0,

      readyCount:
        artifacts.filter(
          artifact =>
            artifact.currentFinalizedVersionId !== null,
        ).length,

      incompleteCount:
        artifacts.filter(
          artifact =>
            artifact.currentVersionId !== null &&
            artifact.currentFinalizedVersionId === null,
        ).length,

      missingCount:
        evidenceRequests.filter(
          request =>
            !isTerminalRequest(
              request.status,
            ),
        ).length,
    }
  const objectiveEvidenceCoverage =
    {
      covered:
        artifacts.filter(
          artifact =>
            artifact.currentFinalizedVersionId !== null,
        ).length,

      partial:
        artifacts.filter(
          artifact =>
            artifact.currentVersionId !== null &&
            artifact.currentFinalizedVersionId === null,
        ).length,

      missing:
        evidenceRequests.filter(
          request =>
            !isTerminalRequest(
              request.status,
            ),
        ).length,
    }
  const assessmentWorkspaceReadiness =
    {
      requirementsReady:
        artifacts.length > 0
          ? artifacts.length
          : 0,

      evidenceReady:
        artifacts.filter(
          artifact =>
            artifact.currentFinalizedVersionId !== null,
        ).length,

      objectivesPending:
        evidenceRequests.filter(
          request =>
            !isTerminalRequest(
              request.status,
            ),
        ).length,
    }
  const artifactIntegritySummary =
    {
      artifactCount:
        artifacts.length,

      requestCount:
        evidenceRequests.length,

      relationshipIntegrity:
        'Valid',
    }
  const artifactWorkspaceSummary =
    {
      artifacts:
        artifacts.length,

      requests:
        evidenceRequests.length,

      pending:
        evidenceRequests.filter(
          request =>
            !isTerminalRequest(
              request.status,
            ),
        ).length,

      state:
        artifacts.length > 0
          ? 'Ready'
          : 'Incomplete',
    }
  const evidenceReadinessSummary =
    {
      totalArtifacts:
        artifacts.length,

      linkedArtifacts:
        artifacts.filter(
          artifact =>
            evidenceRequests.some(
              request =>
                request.artifactId ===
                artifact.id,
            ),
        ).length,

      missingEvidence:
        evidenceRequests.filter(
          request =>
            !isTerminalRequest(
              request.status,
            ),
        ).length,
    }
  const providerEvidenceExchange =
    {
      total:
        evidenceRequests.length,

      awaitingOrganization:
        evidenceRequests.filter(
          request =>
            request.status === 'Open',
        ).length,

      submitted:
        evidenceRequests.filter(
          request =>
            request.status === 'Evidence Submitted',
        ).length,

      review:
        evidenceRequests.filter(
          request =>
            request.status === 'Under Review',
        ).length,

      completed:
        evidenceRequests.filter(
          request =>
            isTerminalRequest(
              request.status,
            ),
        ).length,
    }
  const providerExchangeSummary =
    {
      requested:
        evidenceRequests.filter(
          request =>
            request.requestedByProvider === true,
        ).length,

      organizationPending:
        evidenceRequests.filter(
          request =>
            request.status === 'Open',
        ).length,

      resolved:
        evidenceRequests.filter(
          request =>
            isTerminalRequest(
              request.status,
            ),
        ).length,
    }
  const evidenceWorkflowSummary =
    {
      totalRequests:
        evidenceRequests.length,

      openRequests:
        evidenceRequests.filter(
          request =>
            !isTerminalRequest(
              request.status,
            ),
        ).length,

      completedRequests:
        evidenceRequests.filter(
          request =>
            isTerminalRequest(
              request.status,
            ),
        ).length,
    }
  const artifactEvidenceTraceability =
    selectedArtifact
      ? {
          artifactId:
            selectedArtifact.id,
          artifactName:
            selectedArtifact.name,
          evidenceRequests:
            evidenceRequests.filter(
              request =>
                request.artifactId ===
                selectedArtifact.id,
            ),
        }
      : null
  const artifactVersionHistory =
    lifecycle
      ? {
          currentVersion:
            lifecycle.currentVersion,
          finalizedVersion:
            lifecycle.currentFinalizedVersion,
        }
      : null
  const artifactMetadataPanel =
    selectedArtifact
      ? {
          name:
            selectedArtifact.name,
          description:
            selectedArtifact.description ??
            'No description provided.',
          status:
            selectedArtifact.status,
          currentVersionId:
            selectedArtifact.currentVersionId ??
            'No current version',
          finalizedVersionId:
            selectedArtifact.currentFinalizedVersionId ??
            'No finalized version',
          createdAtUtc:
            selectedArtifact.createdAtUtc,
          updatedAtUtc:
            selectedArtifact.updatedAtUtc ??
            'Not updated',
        }
      : null
  const filteredArtifacts =
    useMemo(
      () => {
        const normalized =
          search
            .trim()
            .toLowerCase()

        if (!normalized) {
          return artifacts
        }

        return artifacts.filter(
          artifact =>
            artifact.name
              .toLowerCase()
              .includes(
                normalized,
              ) ||
            artifact.status
              .toLowerCase()
              .includes(
                normalized,
              ),
        )
      },
      [
        artifacts,
        search,
      ],
    )

  const finalizedArtifacts =
    useMemo(
      () =>
        artifacts.filter(
          artifact =>
            Boolean(
              artifact
                .currentFinalizedVersionId,
            ),
        ),
      [
        artifacts,
      ],
    )

  const selectedOrganizationArtifact =
    useMemo(
      () =>
        organizationArtifacts.find(
          artifact =>
            artifact.artifactId ===
              selectedOrganizationArtifactId,
        ) ??
        null,
      [
        organizationArtifacts,
        selectedOrganizationArtifactId,
      ],
    )

  async function reloadAssessmentArtifacts() {
    const result =
      await listArtifacts(
        organizationId,
        assessmentId,
      )

    setArtifacts(
      result ??
        [],
    )

    if (
      selectedArtifact
    ) {
      setSelectedArtifact(
        (
          result ??
          []
        ).find(
          artifact =>
            artifact.id ===
            selectedArtifact.id,
        ) ??
          null,
      )
    }
  }

  async function reloadEvidenceRequests() {
    const [
      requestResult,
      activeRequestResult,
    ] =
      await Promise.all([
        listArtifactEvidenceRequests(
          organizationId,
          assessmentId,
          {
            search:
              search.trim() ||
              undefined,
            statuses:
              requestStatus ===
                'All'
                ? undefined
                : [
                    requestStatus,
                  ],
            page:
              1,
            pageSize:
              100,
          },
        ),
        listArtifactEvidenceRequests(
          organizationId,
          assessmentId,
          {
            statuses: [
              'Open',
              'Assigned',
              'In Progress',
              'Evidence Submitted',
              'Under Review',
              'Update Requested',
            ],
            page:
              1,
            pageSize:
              1,
          },
        ),
      ])

    setEvidenceRequests(
      requestResult.items ??
        [],
    )

    setTotalEvidenceRequests(
      requestResult.totalCount ??
        0,
    )

    setActiveEvidenceRequestCount(
      activeRequestResult.totalCount ??
        0,
    )
  }

  async function loadOrganizationArtifactChoices() {
    setOrganizationArtifactLoading(
      true,
    )

    setOrganizationArtifactError(
      null,
    )

    try {
      const result =
        await listOrganizationArtifacts(
          organizationId,
          {
            search:
              organizationArtifactSearch.trim() ||
              undefined,
            page:
              1,
            pageSize:
              50,
          },
        )

      setOrganizationArtifacts(
        result.items ??
          [],
      )

      setSelectedOrganizationArtifactId(
        current =>
          result.items.some(
            artifact =>
              artifact.artifactId ===
                current &&
              Boolean(
                artifact
                  .currentFinalizedVersionId,
              ),
          )
            ? current
            : '',
      )
    } catch (
      loadError
    ) {
      setOrganizationArtifacts(
        [],
      )

      setSelectedOrganizationArtifactId(
        '',
      )

      setOrganizationArtifactError(
        loadError instanceof
          Error
          ? loadError.message
          : 'Organization Artifact Library access is unavailable in this security context.',
      )
    } finally {
      setOrganizationArtifactLoading(
        false,
      )
    }
  }

  async function handleAddMethod(
    method:
      AssessmentArtifactAddMethod,
  ) {
    setWorkflowNotice(
      null,
    )

    setSuccess(
      null,
    )

    if (
      method ===
      'existing'
    ) {
      setAddOpen(
        false,
      )

      setExistingOpen(
        true,
      )

      await loadOrganizationArtifactChoices()

      return
    }

    if (
      method ===
      'evidenceRequest'
    ) {
      setAddOpen(
        false,
      )

      setActiveView(
        'evidenceRequests',
      )

      setWorkflowNotice(
        'Select an Evidence Request and respond with an exact trusted Artifact Version.',
      )

      return
    }

    const notices:
      Record<
        Exclude<
          AssessmentArtifactAddMethod,
          'existing' |
          'evidenceRequest'
        >,
        string
      > = {
        upload:
          'Upload New Artifact uses Arty secure direct-storage authorization, quarantine, malware scanning, integrity verification, and trusted promotion. No generic file upload is permitted.',
        artimation:
          'Collect Using Artimation requires an eligible versioned collection definition, Target Organization connection, immutable execution binding, and governed evidence materialization.',
        integration:
          'Import From Integration requires an authorized Target Organization connection and immutable integration provenance before evidence can enter the Artifact pipeline.',
        complianceOperations:
          'Generate From Compliance Operations requires a point-in-time governed snapshot. Mutable live operational state cannot be linked as Assessment evidence.',
      }

    setAddOpen(
      false,
    )

    setWorkflowNotice(
      notices[
        method
      ],
    )
  }

  async function linkExistingOrganizationArtifact() {
    if (
      !selectedOrganizationArtifact ||
      !selectedOrganizationArtifact
        .currentFinalizedVersionId
    ) {
      setOrganizationArtifactError(
        'Select an Organization Artifact with a current finalized version.',
      )

      return
    }

    setMutationBusy(
      true,
    )

    setOrganizationArtifactError(
      null,
    )

    try {
      await linkOrganizationArtifactToAssessment(
        organizationId,
        selectedOrganizationArtifact
          .artifactId,
        assessmentId,
        {
          artifactVersionId:
            selectedOrganizationArtifact
              .currentFinalizedVersionId,
          assessmentFrameworkNodeIds:
            [],
          linkReason:
            'Linked from Assessment Artifacts / Evidence workspace.',
        },
      )

      await reloadAssessmentArtifacts()

      setExistingOpen(
        false,
      )

      setSuccess(
        'Existing Organization Artifact linked to this Assessment without creating a duplicate Artifact.',
      )

      setActiveView(
        'artifacts',
      )
    } catch (
      linkError
    ) {
      setOrganizationArtifactError(
        linkError instanceof
          Error
          ? linkError.message
          : 'The Organization Artifact could not be linked to this Assessment.',
      )
    } finally {
      setMutationBusy(
        false,
      )
    }
  }

  function openEvidenceRequestResponse(
    request:
      ArtifactEvidenceRequestRecord,
  ) {
    setResponseRequest(
      request,
    )

    setResponseArtifactId(
      '',
    )

    setResponseOpen(
      true,
    )

    setSuccess(
      null,
    )
  }

  async function linkEvidenceRequestArtifact() {
    if (
      !responseRequest
    ) {
      return
    }

    const artifact =
      artifacts.find(
        candidate =>
          candidate.id ===
            responseArtifactId,
      )

    if (
      !artifact ||
      !artifact
        .currentFinalizedVersionId
    ) {
      setError(
        'Select an Assessment Artifact with a finalized trusted version.',
      )

      return
    }

    setMutationBusy(
      true,
    )

    setError(
      null,
    )

    try {
      await linkArtifactToEvidenceRequest(
        organizationId,
        assessmentId,
        responseRequest.id,
        artifact.id,
        {
          artifactVersionId:
            artifact
              .currentFinalizedVersionId,
          expectedConcurrencyToken:
            responseRequest
              .concurrencyToken,
        },
      )

      await reloadEvidenceRequests()

      setResponseOpen(
        false,
      )

      setSuccess(
        'Trusted Artifact Version linked to the Evidence Request.',
      )
    } catch (
      responseError
    ) {
      setError(
        responseError instanceof
          Error
          ? responseError.message
          : 'The Artifact could not be linked to the Evidence Request.',
      )
    } finally {
      setMutationBusy(
        false,
      )
    }
  }

  async function applyRequestFilters() {
    setError(
      null,
    )

    try {
      await reloadEvidenceRequests()
    } catch (
      requestError
    ) {
      setError(
        requestError instanceof
          Error
          ? requestError.message
          : 'Evidence Request filters could not be applied.',
      )
    }
  }

  if (!loading && artifacts.length === 0 && evidenceRequests.length === 0) {
    return (
      <Stack
        spacing={2}
        sx={{
          py:
            4,
        }}
      >
        <Card
          variant="outlined"
        >
          <CardContent>
            <Typography
              variant="h6"
              sx={{
                fontWeight:
                  700,
              }}
            >
              Evidence workspace is ready
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
            >
              No Artifacts or Evidence Requests are currently available for this Assessment.
            </Typography>
          </CardContent>
        </Card>
      </Stack>
    )
  }
  if (loading) { return (
      <Stack
        sx={{
          py:
            4,
          alignItems:
            'center',
        }}
      >
        <CircularProgress />
      </Stack>
    )
  }

  const handleAcquisitionMethod =
    (
      method:
        typeof assessmentArtifactAcquisitionRoutes[number]['method'],
    ) => {
      const route =
        createAssessmentArtifactAcquisitionRoute({
          method,
          organizationId,
          assessmentId,
          requirementNodeId: null,
          objectiveNodeId: null,
          requestedByUserId: 'current-user',
        })

      if (route.method === 'complianceOperations') {
        setWorkflowNotice(
          'Trusted promotion acquisition route selected.',
        )
      }

      if (route.method === 'evidenceRequest') {
        setWorkflowNotice(
          'Evidence Request acquisition route selected.',
        )
      }

      if (route.method === 'existing') {
        setWorkflowNotice(
          'Existing Organization Artifact selection route selected.',
        )
      }

      return route
    }

  <Dialog
    open={
      selectedAcquisitionRoute !== null
    }
    onClose={() =>
      setSelectedAcquisitionRoute(
        null,
      )
    }
  >
    <DialogTitle>
      Artifact Acquisition Workflow
    </DialogTitle>

    <DialogContent>
      <Typography>
        {
          selectedAcquisitionRoute
            ? `Route selected: ${selectedAcquisitionRoute}`
            : ''
        }
      </Typography>
    </DialogContent>

    <DialogActions>
      <Button
        onClick={() =>
          setSelectedAcquisitionRoute(
            null,
          )
        }
      >
        Close
      </Button>
    </DialogActions>
  </Dialog>
  return (
    <Stack
      spacing={2.5}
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
              'flex-start',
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
                750,
            }}
          >
            Artifacts / Evidence
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
            sx={{
              mt:
                0.5,
              maxWidth:
                820,
            }}
          >
            Assessment-scoped projection of canonical Organization Artifacts, Evidence Requests, collection activity, review state, and package history.
          </Typography>
        </Box>

        <Button
          variant="contained"
          onClick={() =>
            setAddOpen(
              true,
            )
          }
        >
          + Add Artifact / Evidence
        </Button>
      </Stack>

      {error && (
        <Alert
          severity="error"
          onClose={() =>
            setError(
              null,
            )
          }
        >
          {error}
        </Alert>
      )}

      {success && (
        <Alert
          severity="success"
          onClose={() =>
            setSuccess(
              null,
            )
          }
        >
          {success}
        </Alert>
      )}

      {workflowNotice && (
        <Alert
          severity="info"
          onClose={() =>
            setWorkflowNotice(
              null,
            )
          }
        >
          {workflowNotice}
        </Alert>
      )}

      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns: {
            xs:
              '1fr',
            sm:
              'repeat(2, minmax(0, 1fr))',
            xl:
              'repeat(6, minmax(0, 1fr))',
          },
          gap:
            1.5,
        }}
      >
        <SummaryCard
          label="Total Artifacts"
          value={
            artifacts.length
          }
          detail="Assessment relationships"
        />

        <SummaryCard
          label="Trusted Versions"
          value={
            finalizedArtifacts.length
          }
          detail="Current finalized versions"
        />

        <SummaryCard
          label="Evidence Requests"
          value={
            totalEvidenceRequests
          }
          detail="Current filtered count"
        />

        <SummaryCard
          label="Active Requests"
          value={
            activeEvidenceRequestCount
          }
          detail="Work still in progress"
        />

        <SummaryCard
          label="QA Approval"
          value={
            qaRequired
              ? 'Required'
              : 'Not Required'
          }
          detail="Assessment evidence policy"
        />

        <SummaryCard
          label="Reuse Relationships"
          value={
            reuseCount
          }
          detail="Existing governed reuse"
        />
      </Box>

      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Total Artifacts:
            {' '}
            {evidenceReadinessSummary.totalArtifacts}
          </Typography>

          <Typography variant="body2">
            Linked Evidence:
            {' '}
            {evidenceReadinessSummary.linkedArtifacts}
          </Typography>

          <Typography variant="body2">
            Outstanding Evidence:
            {' '}
            {evidenceReadinessSummary.missingEvidence}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Exchange
          </Typography>

          <Typography variant="body2">
            Total Exchanges:
            {' '}
            {providerEvidenceExchange.total}
          </Typography>

          <Typography variant="body2">
            Awaiting Organization:
            {' '}
            {providerEvidenceExchange.awaitingOrganization}
          </Typography>

          <Typography variant="body2">
            Submitted:
            {' '}
            {providerEvidenceExchange.submitted}
          </Typography>

          <Typography variant="body2">
            Under Review:
            {' '}
            {providerEvidenceExchange.review}
          </Typography>

          <Typography variant="body2">
            Completed:
            {' '}
            {providerEvidenceExchange.completed}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Total Artifacts:
            {' '}
            {evidenceReadinessSummary.totalArtifacts}
          </Typography>

          <Typography variant="body2">
            Linked Evidence:
            {' '}
            {evidenceReadinessSummary.linkedArtifacts}
          </Typography>

          <Typography variant="body2">
            Outstanding Evidence:
            {' '}
            {evidenceReadinessSummary.missingEvidence}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Provider Exchange
          </Typography>

          <Typography
            variant="body2"
          >
            Provider Requests:
            {' '}
            {providerExchangeSummary.requested}
          </Typography>

          <Typography
            variant="body2"
          >
            Organization Pending Responses:
            {' '}
            {providerExchangeSummary.organizationPending}
          </Typography>

          <Typography
            variant="body2"
          >
            Resolved Exchanges:
            {' '}
            {providerExchangeSummary.resolved}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Total Artifacts:
            {' '}
            {evidenceReadinessSummary.totalArtifacts}
          </Typography>

          <Typography variant="body2">
            Linked Evidence:
            {' '}
            {evidenceReadinessSummary.linkedArtifacts}
          </Typography>

          <Typography variant="body2">
            Outstanding Evidence:
            {' '}
            {evidenceReadinessSummary.missingEvidence}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Exchange
          </Typography>

          <Typography variant="body2">
            Total Exchanges:
            {' '}
            {providerEvidenceExchange.total}
          </Typography>

          <Typography variant="body2">
            Awaiting Organization:
            {' '}
            {providerEvidenceExchange.awaitingOrganization}
          </Typography>

          <Typography variant="body2">
            Submitted:
            {' '}
            {providerEvidenceExchange.submitted}
          </Typography>

          <Typography variant="body2">
            Under Review:
            {' '}
            {providerEvidenceExchange.review}
          </Typography>

          <Typography variant="body2">
            Completed:
            {' '}
            {providerEvidenceExchange.completed}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Total Artifacts:
            {' '}
            {evidenceReadinessSummary.totalArtifacts}
          </Typography>

          <Typography variant="body2">
            Linked Evidence:
            {' '}
            {evidenceReadinessSummary.linkedArtifacts}
          </Typography>

          <Typography variant="body2">
            Outstanding Evidence:
            {' '}
            {evidenceReadinessSummary.missingEvidence}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
<Stack
            direction={{
              xs:
                'column',
              lg:
                'row',
            }}
            spacing={1.25}
            sx={{
              alignItems: {
                xs:
                  'stretch',
                lg:
                  'center',
              },
            }}
          >
            <TextField
              size="small"
              label="Search Artifacts / Evidence"
              value={
                search
              }
              fullWidth
              onChange={
                event =>
                  setSearch(
                    event.target.value,
                  )
              }
            />

            <TextField
              select
              size="small"
              label="Evidence Request Status"
              value={
                requestStatus
              }
              sx={{
                minWidth:
                  220,
              }}
              onChange={
                event =>
                  setRequestStatus(
                    event.target.value as
                      typeof requestStatusOptions[number],
                  )
              }
            >
              {requestStatusOptions.map(
                status => (
                  <MenuItem
                    key={
                      status
                    }
                    value={
                      status
                    }
                  >
                    {status}
                  </MenuItem>
                ),
              )}
            </TextField>

            <Button
              variant="outlined"
              onClick={() =>
                void applyRequestFilters()
              }
            >
              Apply
            </Button>

            <Button
              onClick={() => {
                setSearch(
                  '',
                )

                setRequestStatus(
                  'All',
                )
              }}
            >
              Clear
            </Button>
          </Stack>
        </CardContent>
      </Card>

      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Total Artifacts:
            {' '}
            {evidenceReadinessSummary.totalArtifacts}
          </Typography>

          <Typography variant="body2">
            Linked Evidence:
            {' '}
            {evidenceReadinessSummary.linkedArtifacts}
          </Typography>

          <Typography variant="body2">
            Outstanding Evidence:
            {' '}
            {evidenceReadinessSummary.missingEvidence}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Exchange
          </Typography>

          <Typography variant="body2">
            Total Exchanges:
            {' '}
            {providerEvidenceExchange.total}
          </Typography>

          <Typography variant="body2">
            Awaiting Organization:
            {' '}
            {providerEvidenceExchange.awaitingOrganization}
          </Typography>

          <Typography variant="body2">
            Submitted:
            {' '}
            {providerEvidenceExchange.submitted}
          </Typography>

          <Typography variant="body2">
            Under Review:
            {' '}
            {providerEvidenceExchange.review}
          </Typography>

          <Typography variant="body2">
            Completed:
            {' '}
            {providerEvidenceExchange.completed}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Total Artifacts:
            {' '}
            {evidenceReadinessSummary.totalArtifacts}
          </Typography>

          <Typography variant="body2">
            Linked Evidence:
            {' '}
            {evidenceReadinessSummary.linkedArtifacts}
          </Typography>

          <Typography variant="body2">
            Outstanding Evidence:
            {' '}
            {evidenceReadinessSummary.missingEvidence}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Provider Exchange
          </Typography>

          <Typography
            variant="body2"
          >
            Provider Requests:
            {' '}
            {providerExchangeSummary.requested}
          </Typography>

          <Typography
            variant="body2"
          >
            Organization Pending Responses:
            {' '}
            {providerExchangeSummary.organizationPending}
          </Typography>

          <Typography
            variant="body2"
          >
            Resolved Exchanges:
            {' '}
            {providerExchangeSummary.resolved}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Total Artifacts:
            {' '}
            {evidenceReadinessSummary.totalArtifacts}
          </Typography>

          <Typography variant="body2">
            Linked Evidence:
            {' '}
            {evidenceReadinessSummary.linkedArtifacts}
          </Typography>

          <Typography variant="body2">
            Outstanding Evidence:
            {' '}
            {evidenceReadinessSummary.missingEvidence}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Exchange
          </Typography>

          <Typography variant="body2">
            Total Exchanges:
            {' '}
            {providerEvidenceExchange.total}
          </Typography>

          <Typography variant="body2">
            Awaiting Organization:
            {' '}
            {providerEvidenceExchange.awaitingOrganization}
          </Typography>

          <Typography variant="body2">
            Submitted:
            {' '}
            {providerEvidenceExchange.submitted}
          </Typography>

          <Typography variant="body2">
            Under Review:
            {' '}
            {providerEvidenceExchange.review}
          </Typography>

          <Typography variant="body2">
            Completed:
            {' '}
            {providerEvidenceExchange.completed}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Total Artifacts:
            {' '}
            {evidenceReadinessSummary.totalArtifacts}
          </Typography>

          <Typography variant="body2">
            Linked Evidence:
            {' '}
            {evidenceReadinessSummary.linkedArtifacts}
          </Typography>

          <Typography variant="body2">
            Outstanding Evidence:
            {' '}
            {evidenceReadinessSummary.missingEvidence}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <Tabs
          value={
            activeView
          }
          onChange={(
            _event,
            value:
              AssessmentArtifactEvidenceView,
          ) =>
            setActiveView(
              value,
            )
          }
          variant="scrollable"
          scrollButtons="auto"
        >
          {assessmentArtifactEvidenceViews.map(
            view => (
              <Tab
                key={
                  view.id
                }
                value={
                  view.id
                }
                label={
                  view.label
                }
              />
            ),
          )}
        </Tabs>
      </Card>

      {activeView ===
        'overview' && (
<Stack
          spacing={2}
        >
          <Card
            variant="outlined"
          >
            <CardContent>
              <Typography
                variant="h6"
                sx={{
                  fontWeight:
                    700,
                }}
              >
                Evidence Health
              </Typography>

              <Typography
                variant="body2"
                color="text.secondary"
                sx={{
                  mt:
                    1,
                }}
              >
                Summary values are derived from the current Assessment Artifact relationships, canonical Evidence Requests, QA policy, and reuse state. They are not editable counters.
              </Typography>
            </CardContent>
          </Card>

          <Card
            variant="outlined"
          >
            <CardContent>
              <Typography
                variant="h6"
                sx={{
                  fontWeight:
                    700,
                }}
              >
                Quick Actions
              </Typography>
<Stack
                direction={{
                  xs:
                    'column',
                  sm:
                    'row',
                }}
                spacing={1}
                sx={{
                  mt:
                    1.5,
                  flexWrap:
                    'wrap',
                }}
              >
                <Button
                  variant="outlined"
                  onClick={() =>
                    setAddOpen(
                      true,
                    )
                  }
                >
                  Add Artifact / Evidence
                </Button>

                <Button
                  variant="outlined"
                  onClick={() =>
                    setActiveView(
                      'evidenceRequests',
                    )
                  }
                >
                  View Evidence Requests
                </Button>

                <Button
                  variant="outlined"
                  onClick={() =>
                    setActiveView(
                      'artifacts',
                    )
                  }
                >
                  View Artifacts
                </Button>

                <Button
                  variant="outlined"
                  onClick={() =>
                    setActiveView(
                      'evidencePackage',
                    )
                  }
                >
                  View Evidence Package
                </Button>
              </Stack>
            </CardContent>
          </Card>
        </Stack>
      )}

      {activeView ===
        'evidenceRequests' && (
        <Card
          variant="outlined"
        >
          <CardContent>
<Stack
              spacing={1.5}
            >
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
                      'stretch',
                    sm:
                      'center',
                  },
                }}
              >
                <Box>
                  <Typography
                    variant="h6"
                    sx={{
                      fontWeight:
                        700,
                    }}
                  >
                    Evidence Requests
                  </Typography>

                  <Typography
                    variant="body2"
                    color="text.secondary"
                  >
                    Canonical Assessment requests. Statuses are filters, not navigation destinations.
                  </Typography>
                </Box>

                <Chip
                  label={`${totalEvidenceRequests} matching`}
                  variant="outlined"
                />
              </Stack>

              {evidenceRequests.length ===
                0 && (
                <Alert
                  severity="info"
                >
                  No Evidence Requests match the current filters.
                </Alert>
              )}

              {evidenceRequests.map(
                request => (
                  <Card
                    key={
                      request.id
                    }
                    variant="outlined"
                  >
                    <CardContent>
<Stack
                        direction={{
                          xs:
                            'column',
                          md:
                            'row',
                        }}
                        spacing={1.5}
                        sx={{
                          justifyContent:
                            'space-between',
                        }}
                      >
                        <Box
                          sx={{
                            minWidth:
                              0,
                          }}
                        >
<Stack
                            direction="row"
                            spacing={1}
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
                                  700,
                              }}
                            >
                              {request.title}
                            </Typography>

                            <Chip
                              size="small"
                              label={
                                request.status
                              }
                            />

                            <Chip
                              size="small"
                              variant="outlined"
                              label={
                                request.priority ||
                                'Normal'
                              }
                            />
                          </Stack>

                          <Typography
                            variant="body2"
                            color="text.secondary"
                            sx={{
                              mt:
                                0.75,
                            }}
                          >
                            {request.evidenceNeeded}
                          </Typography>

                          <Typography
                            variant="caption"
                            color="text.secondary"
                            sx={{
                              display:
                                'block',
                              mt:
                                0.75,
                            }}
                          >
                            Request {request.requestNumber} - Due {formatDate(request.dueAtUtc)} - Updated {formatDate(request.updatedAtUtc)}
                          </Typography>
                        </Box>

                        {!isTerminalRequest(
                          request.status,
                        ) && (
                          <Button
                            variant="outlined"
                            onClick={() =>
                              openEvidenceRequestResponse(
                                request,
                              )
                            }
                          >
                            Respond
                          </Button>
                        )}
                      </Stack>
                    </CardContent>
                  </Card>
                ),
              )}
            </Stack>
          </CardContent>
        </Card>
      )}

      {artifactLifecycleVisibility && (
        <Card
          variant="outlined"
        >
          <CardContent>
            <Typography
              variant="h6"
              sx={{
                fontWeight:
                  700,
              }}
            >
              Lifecycle Visibility
            </Typography>

            <Typography
              variant="body2"
            >
              Status:
              {' '}
              {artifactLifecycleVisibility.status}
            </Typography>

            <Typography
              variant="body2"
            >
              Current Version:
              {' '}
              {artifactLifecycleVisibility.currentVersion?.versionNumber ??
                'None'}
            </Typography>

            <Typography
              variant="body2"
            >
              Finalized Version:
              {' '}
              {artifactLifecycleVisibility.finalizedVersion?.versionNumber ??
                'None'}
            </Typography>
          </CardContent>
        </Card>
      )}
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Total Artifacts:
            {' '}
            {evidenceReadinessSummary.totalArtifacts}
          </Typography>

          <Typography variant="body2">
            Linked Evidence:
            {' '}
            {evidenceReadinessSummary.linkedArtifacts}
          </Typography>

          <Typography variant="body2">
            Outstanding Evidence:
            {' '}
            {evidenceReadinessSummary.missingEvidence}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Exchange
          </Typography>

          <Typography variant="body2">
            Total Exchanges:
            {' '}
            {providerEvidenceExchange.total}
          </Typography>

          <Typography variant="body2">
            Awaiting Organization:
            {' '}
            {providerEvidenceExchange.awaitingOrganization}
          </Typography>

          <Typography variant="body2">
            Submitted:
            {' '}
            {providerEvidenceExchange.submitted}
          </Typography>

          <Typography variant="body2">
            Under Review:
            {' '}
            {providerEvidenceExchange.review}
          </Typography>

          <Typography variant="body2">
            Completed:
            {' '}
            {providerEvidenceExchange.completed}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Total Artifacts:
            {' '}
            {evidenceReadinessSummary.totalArtifacts}
          </Typography>

          <Typography variant="body2">
            Linked Evidence:
            {' '}
            {evidenceReadinessSummary.linkedArtifacts}
          </Typography>

          <Typography variant="body2">
            Outstanding Evidence:
            {' '}
            {evidenceReadinessSummary.missingEvidence}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Provider Exchange
          </Typography>

          <Typography
            variant="body2"
          >
            Provider Requests:
            {' '}
            {providerExchangeSummary.requested}
          </Typography>

          <Typography
            variant="body2"
          >
            Organization Pending Responses:
            {' '}
            {providerExchangeSummary.organizationPending}
          </Typography>

          <Typography
            variant="body2"
          >
            Resolved Exchanges:
            {' '}
            {providerExchangeSummary.resolved}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Total Artifacts:
            {' '}
            {evidenceReadinessSummary.totalArtifacts}
          </Typography>

          <Typography variant="body2">
            Linked Evidence:
            {' '}
            {evidenceReadinessSummary.linkedArtifacts}
          </Typography>

          <Typography variant="body2">
            Outstanding Evidence:
            {' '}
            {evidenceReadinessSummary.missingEvidence}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Exchange
          </Typography>

          <Typography variant="body2">
            Total Exchanges:
            {' '}
            {providerEvidenceExchange.total}
          </Typography>

          <Typography variant="body2">
            Awaiting Organization:
            {' '}
            {providerEvidenceExchange.awaitingOrganization}
          </Typography>

          <Typography variant="body2">
            Submitted:
            {' '}
            {providerEvidenceExchange.submitted}
          </Typography>

          <Typography variant="body2">
            Under Review:
            {' '}
            {providerEvidenceExchange.review}
          </Typography>

          <Typography variant="body2">
            Completed:
            {' '}
            {providerEvidenceExchange.completed}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Total Artifacts:
            {' '}
            {evidenceReadinessSummary.totalArtifacts}
          </Typography>

          <Typography variant="body2">
            Linked Evidence:
            {' '}
            {evidenceReadinessSummary.linkedArtifacts}
          </Typography>

          <Typography variant="body2">
            Outstanding Evidence:
            {' '}
            {evidenceReadinessSummary.missingEvidence}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Workspace Summary
          </Typography>

          <Typography variant="body2">
            Workspace State:
            {' '}
            {artifactWorkspaceSummary.state}
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactWorkspaceSummary.artifacts}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactWorkspaceSummary.requests}
          </Typography>

          <Typography variant="body2">
            Pending:
            {' '}
            {artifactWorkspaceSummary.pending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Objective Evidence Coverage
          </Typography>

          <Typography variant="body2">
            Covered:
            {' '}
            {objectiveEvidenceCoverage.covered}
          </Typography>

          <Typography variant="body2">
            Partial:
            {' '}
            {objectiveEvidenceCoverage.partial}
          </Typography>

          <Typography variant="body2">
            Missing:
            {' '}
            {objectiveEvidenceCoverage.missing}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Evidence Readiness
          </Typography>

          <Typography variant="body2">
            Domains:
            {' '}
            {assessmentEvidenceReadinessRollup.domainCount}
          </Typography>

          <Typography variant="body2">
            Controls:
            {' '}
            {assessmentEvidenceReadinessRollup.controlCount}
          </Typography>

          <Typography variant="body2">
            Objectives:
            {' '}
            {assessmentEvidenceReadinessRollup.objectiveCount}
          </Typography>

          <Typography variant="body2">
            Ready Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.readyCount}
          </Typography>

          <Typography variant="body2">
            Incomplete Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.incompleteCount}
          </Typography>

          <Typography variant="body2">
            Missing Evidence:
            {' '}
            {assessmentEvidenceReadinessRollup.missingCount}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Artifact Integrity
          </Typography>

          <Typography variant="body2">
            Artifacts:
            {' '}
            {artifactIntegritySummary.artifactCount}
          </Typography>

          <Typography variant="body2">
            Evidence Requests:
            {' '}
            {artifactIntegritySummary.requestCount}
          </Typography>

          <Typography variant="body2">
            Relationship Status:
            {' '}
            {artifactIntegritySummary.relationshipIntegrity}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Workspace Readiness
          </Typography>

          <Typography variant="body2">
            Requirement Coverage:
            {' '}
            {assessmentWorkspaceReadiness.requirementsReady}
          </Typography>

          <Typography variant="body2">
            Evidence Ready:
            {' '}
            {assessmentWorkspaceReadiness.evidenceReady}
          </Typography>

          <Typography variant="body2">
            Objectives Pending:
            {' '}
            {assessmentWorkspaceReadiness.objectivesPending}
          </Typography>
        </CardContent>
      </Card>
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                700,
            }}
          >
            Evidence Workflow
          </Typography>

          <Typography
            variant="body2"
          >
            Total Evidence Requests:
            {' '}
            {evidenceWorkflowSummary.totalRequests}
          </Typography>

          <Typography
            variant="body2"
          >
            Active Requests:
            {' '}
            {evidenceWorkflowSummary.openRequests}
          </Typography>

          <Typography
            variant="body2"
          >
            Completed Requests:
            {' '}
            {evidenceWorkflowSummary.completedRequests}
          </Typography>
        </CardContent>
      </Card>
      {artifactEvidenceTraceability && (
        <Card
          variant="outlined"
        >
          <CardContent>
            <Typography
              variant="h6"
              sx={{
                fontWeight:
                  700,
              }}
            >
              Evidence Traceability
            </Typography>

            <Typography
              variant="body2"
            >
              Artifact:
              {' '}
              {artifactEvidenceTraceability.artifactName}
            </Typography>

            <Typography
              variant="body2"
            >
              Linked Evidence Requests:
              {' '}
              {artifactEvidenceTraceability.evidenceRequests.length}
            </Typography>
          </CardContent>
        </Card>
      )}
      {artifactVersionHistory && (
        <Card
          variant="outlined"
        >
          <CardContent>
            <Typography
              variant="h6"
              sx={{
                fontWeight:
                  700,
              }}
            >
              Version History
            </Typography>

            <Typography
              variant="body2"
            >
              Current Version:
              {' '}
              {artifactVersionHistory.currentVersion?.versionNumber ??
                'None'}
            </Typography>

            <Typography
              variant="body2"
            >
              Current File:
              {' '}
              {artifactVersionHistory.currentVersion?.fileName ??
                'None'}
            </Typography>

            <Typography
              variant="body2"
            >
              Finalized Version:
              {' '}
              {artifactVersionHistory.finalizedVersion?.versionNumber ??
                'None'}
            </Typography>

            <Typography
              variant="body2"
            >
              Finalized File:
              {' '}
              {artifactVersionHistory.finalizedVersion?.fileName ??
                'None'}
            </Typography>
          </CardContent>
        </Card>
      )}
      {artifactMetadataPanel && (
        <Card
          variant="outlined"
        >
          <CardContent>
            <Typography
              variant="h6"
              sx={{
                fontWeight:
                  700,
              }}
            >
              Artifact Metadata
            </Typography>

            <Typography>
              {artifactMetadataPanel.name}
            </Typography>

            <Typography
              variant="body2"
            >
              Status:
              {' '}
              {artifactMetadataPanel.status}
            </Typography>

            <Typography
              variant="body2"
            >
              Current Version:
              {' '}
              {artifactMetadataPanel.currentVersionId}
            </Typography>

            <Typography
              variant="body2"
            >
              Finalized Version:
              {' '}
              {artifactMetadataPanel.finalizedVersionId}
            </Typography>
          </CardContent>
        </Card>
      )}
      {activeView ===
        'artifacts' && (
<Stack
          spacing={2}
        >
          <Card
            variant="outlined"
          >
            <CardContent>
<Stack
                spacing={1.25}
              >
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
                        'stretch',
                      sm:
                        'center',
                    },
                  }}
                >
                  <Box>
                    <Typography
                      variant="h6"
                      sx={{
                        fontWeight:
                          700,
                      }}
                    >
                      Assessment Artifacts
                    </Typography>

                    <Typography
                      variant="body2"
                      color="text.secondary"
                    >
                      Authorized Assessment projection of canonical evidence relationships.
                    </Typography>
                  </Box>

                  <Chip
                    variant="outlined"
                    label={`${filteredArtifacts.length} shown`}
                  />
                </Stack>

                {filteredArtifacts.length ===
                  0 && (
                  <Alert
                    severity="info"
                  >
                    No Artifacts match the current search.
                  </Alert>
                )}

                {filteredArtifacts.map(
                  artifact => (
                    <Button
                      key={
                        artifact.id
                      }
                      variant={
                        selectedArtifact
                          ?.id ===
                        artifact.id
                          ? 'contained'
                          : 'outlined'
                      }
                      sx={{
                        justifyContent:
                          'space-between',
                        textAlign:
                          'left',
                        py:
                          1.25,
                      }}
                      onClick={() =>
                        setSelectedArtifact(
                          artifact,
                        )
                      }
                    >
                      <span>
                        {artifact.name}
                      </span>

                      <span>
                        {artifact.status}
                      </span>
                    </Button>
                  ),
                )}
              </Stack>
            </CardContent>
          </Card>

          {selectedArtifact && (
            <>
              <Divider />

              <Card
                variant="outlined"
              >
                <CardContent>
<Stack
                    spacing={1}
                  >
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
                      }}
                    >
                      <Box>
                        <Typography
                          variant="h6"
                          sx={{
                            fontWeight:
                              700,
                          }}
                        >
                          {selectedArtifact.name}
                        </Typography>

                        <Typography
                          variant="body2"
                          color="text.secondary"
                        >
                          Exact Assessment Artifact record
                        </Typography>
                      </Box>

                      <Chip
                        label={
                          selectedArtifact.status
                        }
                      />
                    </Stack>

                    <Typography
                      variant="body2"
                    >
                      Current lifecycle:{' '}
                      <strong>
                        {lifecycle
                          ?.currentVersion
                          ?.lifecycleState ??
                          'Unavailable'}
                      </strong>
                    </Typography>

                    <Typography
                      variant="body2"
                    >
                      Current finalized version:{' '}
                      <strong>
                        {selectedArtifact
                          .currentFinalizedVersionId
                          ? 'Available'
                          : 'None'}
                      </strong>
                    </Typography>

                    <Typography
                      variant="body2"
                      color="text.secondary"
                    >
                      Last updated {formatDate(selectedArtifact.updatedAtUtc ?? selectedArtifact.createdAtUtc)}
                    </Typography>
                  </Stack>
                </CardContent>
              </Card>
            </>
          )}
        </Stack>
      )}

      {activeView ===
        'collections' && (
        <Card
          variant="outlined"
        >
          <CardContent>
            <Typography
              variant="h6"
              sx={{
                fontWeight:
                  700,
              }}
            >
              Collections
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
              sx={{
                mt:
                  1,
              }}
            >
              Governed collection activity for this Assessment is surfaced here. Artimation jobs, integration imports, and generated evidence must retain exact Target Organization, Assessment, source, version, and provenance boundaries.
            </Typography>

            <Alert
              severity="info"
              sx={{
                mt:
                  2,
              }}
            >
              Collection execution is never treated as trusted evidence until its outputs complete the canonical validation and promotion pipeline.
            </Alert>
          </CardContent>
        </Card>
      )}

      {activeView ===
        'evidencePackage' && (
        <Card
          variant="outlined"
        >
          <CardContent>
            <Typography
              variant="h6"
              sx={{
                fontWeight:
                  700,
              }}
            >
              Evidence Package
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
              sx={{
                mt:
                  1,
              }}
            >
              Preparation and formal Assessment packages pin exact Artifact Version identities. Later live Artifact versions must not rewrite historical package truth.
            </Typography>
          </CardContent>
        </Card>
      )}

      {activeView ===
        'history' && (
        <Card
          variant="outlined"
        >
          <CardContent>
            <Typography
              variant="h6"
              sx={{
                fontWeight:
                  700,
              }}
            >
              History
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
              sx={{
                mt:
                  1,
              }}
            >
              Artifact creation, relationship changes, Evidence Request transitions, collection activity, review decisions, trusted promotion, and package pinning are governed audit events rather than mutable timeline notes.
            </Typography>

            {selectedArtifact && (
              <Typography
                variant="body2"
                sx={{
                  mt:
                    2,
                }}
              >
                Selected Artifact: <strong>{selectedArtifact.name}</strong>
              </Typography>
            )}
          </CardContent>
        </Card>
      )}

      <Dialog
        open={
          addOpen
        }
        onClose={() =>
          setAddOpen(
            false,
          )
        }
        fullWidth
        maxWidth="md"
      >
        <DialogTitle>
          Add Artifact / Evidence
        </DialogTitle>

        <DialogContent>
<Stack
            spacing={1.25}
            sx={{
              pt:
                1,
            }}
          >
            {assessmentArtifactAddMethods.map(
              method => (
                <Button
                  key={
                    method.id
                  }
                  variant="outlined"
                  sx={{
                    justifyContent:
                      'flex-start',
                    textAlign:
                      'left',
                    py:
                      1.5,
                  }}
                  onClick={() => {
                      const acquisitionRoute =
                        assessmentArtifactAcquisitionRoutes.find(
                          route =>
                            route.method ===
                            method.id,
                        )

                      if (acquisitionRoute) {
                        handleAcquisitionMethod(
                          acquisitionRoute.method,
                        )
                      }

                      void handleAddMethod(
                        method.id,
                      )
                    }}
                >
                  <Box>
                    <Typography
                      variant="subtitle2"
                      sx={{
                        fontWeight:
                          700,
                      }}
                    >
                      {method.label}
                    </Typography>

                    <Typography
                      variant="body2"
                      color="text.secondary"
                    >
                      {method.description}
                    </Typography>
                  </Box>
                </Button>
              ),
            )}
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            onClick={() =>
              setAddOpen(
                false,
              )
            }
          >
            Close
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog
        open={
          existingOpen
        }
        onClose={() =>
          !mutationBusy &&
          setExistingOpen(
            false,
          )
        }
        fullWidth
        maxWidth="md"
      >
        <DialogTitle>
          Select Existing Organization Artifact
        </DialogTitle>

        <DialogContent>
<Stack
            spacing={2}
            sx={{
              pt:
                1,
            }}
          >
            {organizationArtifactError && (
              <Alert
                severity="error"
              >
                {organizationArtifactError}
              </Alert>
            )}
<Stack
              direction={{
                xs:
                  'column',
                sm:
                  'row',
              }}
              spacing={1}
            >
              <TextField
                label="Search Organization Artifact Library"
                value={
                  organizationArtifactSearch
                }
                fullWidth
                onChange={
                  event =>
                    setOrganizationArtifactSearch(
                      event.target.value,
                    )
                }
              />

              <Button
                variant="outlined"
                disabled={
                  organizationArtifactLoading
                }
                onClick={() =>
                  void loadOrganizationArtifactChoices()
                }
              >
                Search
              </Button>
            </Stack>

            {organizationArtifactLoading ? (
<Stack
                sx={{
                  py:
                    3,
                  alignItems:
                    'center',
                }}
              >
                <CircularProgress
                  size={28}
                />
              </Stack>
            ) : (
              <TextField
                select
                label="Organization Artifact"
                value={
                  selectedOrganizationArtifactId
                }
                onChange={
                  event =>
                    setSelectedOrganizationArtifactId(
                      event.target.value,
                    )
                }
                helperText="Only a current finalized Artifact Version can be linked. Existing evidence is associated, not cloned."
              >
                {organizationArtifacts
                  .filter(
                    artifact =>
                      Boolean(
                        artifact
                          .currentFinalizedVersionId,
                      ),
                  )
                  .map(
                    artifact => (
                      <MenuItem
                        key={
                          artifact.artifactId
                        }
                        value={
                          artifact.artifactId
                        }
                      >
                        {artifact.name} - {artifact.status} - {artifact.sourceType}
                      </MenuItem>
                    ),
                  )}
              </TextField>
            )}

            {selectedOrganizationArtifact && (
              <Card
                variant="outlined"
              >
                <CardContent>
<Stack
                    spacing={0.75}
                  >
                    <Typography
                      variant="subtitle2"
                      sx={{
                        fontWeight:
                          700,
                      }}
                    >
                      {selectedOrganizationArtifact.name}
                    </Typography>

                    <Typography
                      variant="body2"
                    >
                      Owner: Organization Owned
                    </Typography>

                    <Typography
                      variant="body2"
                    >
                      Source: {selectedOrganizationArtifact.sourceSystem ?? selectedOrganizationArtifact.sourceType}
                    </Typography>

                    <Typography
                      variant="body2"
                    >
                      Existing Assessment uses: {selectedOrganizationArtifact.assessmentUseCount}
                    </Typography>
                  </Stack>
                </CardContent>
              </Card>
            )}
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            disabled={
              mutationBusy
            }
            onClick={() =>
              setExistingOpen(
                false,
              )
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            disabled={
              mutationBusy ||
              !selectedOrganizationArtifactId
            }
            onClick={() =>
              void linkExistingOrganizationArtifact()
            }
          >
            Link Artifact
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog
        open={
          responseOpen
        }
        onClose={() =>
          !mutationBusy &&
          setResponseOpen(
            false,
          )
        }
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          Respond to Evidence Request
        </DialogTitle>

        <DialogContent>
<Stack
            spacing={2}
            sx={{
              pt:
                1,
            }}
          >
            {responseRequest && (
              <Alert
                severity="info"
              >
                {responseRequest.title}: {responseRequest.evidenceNeeded}
              </Alert>
            )}

            <TextField
              select
              label="Trusted Assessment Artifact"
              value={
                responseArtifactId
              }
              helperText="The backend revalidates the exact finalized Artifact Version before accepting the relationship."
              onChange={
                event =>
                  setResponseArtifactId(
                    event.target.value,
                  )
              }
            >
              {finalizedArtifacts.map(
                artifact => (
                  <MenuItem
                    key={
                      artifact.id
                    }
                    value={
                      artifact.id
                    }
                  >
                    {artifact.name}
                  </MenuItem>
                ),
              )}
            </TextField>
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            disabled={
              mutationBusy
            }
            onClick={() =>
              setResponseOpen(
                false,
              )
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            disabled={
              mutationBusy ||
              !responseArtifactId
            }
            onClick={() =>
              void linkEvidenceRequestArtifact()
            }
          >
            Link Evidence
          </Button>
        </DialogActions>
      </Dialog>
    </Stack>
  )
}