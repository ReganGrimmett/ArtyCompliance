import type { ReactNode } from 'react'
import { useCallback, useLayoutEffect, useMemo, useRef, useState } from 'react'
import { Alert, Box, Button, Dialog, DialogContent, DialogTitle, Stack } from '@mui/material'
import { useArtySession } from '../../../auth/ArtySessionContext'
import { artyPermissions, hasPermission } from '../../../auth/permissions'
import { listArtifactEvidenceRequests } from '../../../services/api/artifactEvidenceRequests'
import type { ArtifactEvidenceRequestRecord } from '../../../services/api/artifactEvidenceRequests'
import { getAssessmentConfiguration } from '../../../services/api/assessmentConfiguration'
import { useAssessmentWorkspace } from '../components/workspace/useAssessmentWorkspace'
import { canAccessAssessmentWorkspaceSection } from '../models/assessmentWorkspacePermissionContext'
import { subscribeAssessmentProjectionChanged } from '../models/assessmentProjectionInvalidation'
import {
  buildAssessmentControlMapProjection,
  type AssessmentControlMapProjection,
} from './assessmentControlMapModel'
import {
  createAssessmentControlMapPresentationState,
  normalizeAssessmentControlMapZoom,
  type AssessmentControlMapLevel,
} from './assessmentControlMapState'
import {
  assessmentControlMapSelection, assessmentControlMapSelectionNode,
  assessmentControlMapSelectionFromSearch, assessmentControlMapRequirementsUrl,
  createAssessmentControlMapNavigationBridge,
} from './assessmentControlMapNavigation'
import { AssessmentControlMapBridgeContext } from './AssessmentControlMapBridgeContext'
import { assessmentControlMapActiveFilterCount } from './assessmentControlMapQuery'
import { loadAssessmentControlMapEvidence } from './assessmentControlMapEvidence'
import AssessmentControlMapLauncher from './AssessmentControlMapLauncher'
import AssessmentControlMapShell from './AssessmentControlMapShell'
import AssessmentControlMapDiagram from './AssessmentControlMapDiagram'
import {
  filterAssessmentControlMapForView, enterAssessmentControlMapVisualization, focusAssessmentControlMapDomainForView, resetAssessmentControlMapForView,
  selectAssessmentControlMapControlForView, setAssessmentControlMapLevelForView,
} from './assessmentControlMapViewActions'
import AssessmentControlMapFilters from './AssessmentControlMapFilters'
import { enterAssessmentControlMapSwimlane } from './assessmentControlMapSwimlaneModel'
import { canReadAssessmentControlMapOpenTasks } from './assessmentControlMapOpenTasks'

type EvidenceSnapshot = {
  status: 'idle' | 'loading' | 'ready' | 'unavailable'
  items: ArtifactEvidenceRequestRecord[]
}
function ControlMapSession({ children, permitted, openTasksPermitted }: {
  children: ReactNode; permitted: boolean; openTasksPermitted: boolean
}) {
  const { organizationId, assessmentId, execution, openSection, section } = useAssessmentWorkspace()
  const [bridge] = useState(createAssessmentControlMapNavigationBridge)
  const [open, setOpen] = useState(false)
  const [filtersOpen, setFiltersOpen] = useState(false)
  const [fitToView, setFitToView] = useState(false)
  const [currentNodeId, setCurrentNodeId] = useState<string | null>(null)
  const [presentation, setPresentation] = useState(() => createAssessmentControlMapPresentationState(null))
  const [evidence, setEvidence] = useState<EvidenceSnapshot>({ status: 'idle', items: [] })
  const [assessorLabels, setAssessorLabels] = useState<ReadonlyMap<string, string>>(new Map())
  const [navigationError, setNavigationError] = useState<string | null>(null)
  const [navigating, setNavigating] = useState(false)
  const [nowUtc, setNowUtc] = useState(Date.now)
  const projectionRef = useRef<AssessmentControlMapProjection | null>(null)
  const openRef = useRef(false)
  const requestSequence = useRef(0)
  const lastOpenedNode = useRef<string | null | undefined>(undefined)
  const hasVisitedHalfBubble = useRef(false)
  const hasVisitedSwimlane = useRef(false)
  const projectionResult = useMemo(() => {
    if (!permitted) return { projection: null, error: 'Control Map access is not available in this context.' }
    try {
      return {
        projection: buildAssessmentControlMapProjection({
          organizationId, assessmentId, execution, currentAssessmentNodeId: currentNodeId, openTasksPermitted,
          // ResolvedAtUtc is set by the canonical Evidence Request lifecycle, not inferred from uploads.
          evidenceRequests: evidence.status === 'ready' ? evidence.items.filter(item => !item.resolvedAtUtc) : [],
        }),
        error: null,
      }
    } catch {
      return { projection: null, error: 'The current Assessment hierarchy could not be projected safely. Refresh the workspace.' }
    }
  }, [organizationId, assessmentId, execution, currentNodeId, evidence, permitted, openTasksPermitted])
  const projection = projectionResult.projection

  useLayoutEffect(() => bridge.activate(), [bridge])
  useLayoutEffect(() => {
    projectionRef.current = projection
    return () => { projectionRef.current = null }
  }, [projection])
  useLayoutEffect(() => () => {
    openRef.current = false
    requestSequence.current++
    bridge.cancel()
  }, [bridge])

  const readProjection = useCallback(() => {
    if (!projectionRef.current) throw new Error('The Assessment access context changed.')
    return projectionRef.current
  }, [])

  const refreshEvidence = useCallback(async () => {
    const request = ++requestSequence.current
    const cancelled = () => request !== requestSequence.current || !openRef.current
    setEvidence({ status: 'loading', items: [] })
    setNowUtc(Date.now())
    try {
      const items = await loadAssessmentControlMapEvidence(organizationId, assessmentId,
        (page, pageSize) => listArtifactEvidenceRequests(organizationId, assessmentId, { page, pageSize }), cancelled)
      if (cancelled()) return
      const latest = readProjection()
      if (latest.scope.organizationId !== organizationId || latest.scope.assessmentId !== assessmentId)
        throw new Error('Evidence scope changed.')
      // Reject invalid Control links before publishing any request projection.
      buildAssessmentControlMapProjection({ organizationId, assessmentId, execution,
        evidenceRequests: items.filter(item => !item.resolvedAtUtc) })
      setEvidence({ status: 'ready', items })
    } catch {
      if (!cancelled()) setEvidence({ status: 'unavailable', items: [] })
    }
  }, [organizationId, assessmentId, execution, readProjection])

  useLayoutEffect(() => subscribeAssessmentProjectionChanged(detail => {
    if (openRef.current && detail.organizationId === organizationId && detail.assessmentId === assessmentId)
      void refreshEvidence()
  }), [organizationId, assessmentId, refreshEvidence])

  const handleOpen = () => {
    if (!projection) return
    const selection = bridge.readSelection() ?? assessmentControlMapSelectionFromSearch(projection, window.location.search)
    const id = assessmentControlMapSelectionNode(selection)
    const canonical = assessmentControlMapSelection(projection, id)
    setCurrentNodeId(id)
    if (lastOpenedNode.current !== id) {
      setFitToView(false)
      setPresentation(current => ({
        ...current, level: current.visualization === 'orbital' ? 'families' : 'controls', zoomPercent: 100, focusedFamilyAssessmentNodeId: null,
        focusedControlAssessmentNodeId: canonical.controlId, hoveredControlAssessmentNodeId: null,
      }))
    }
    lastOpenedNode.current = id
    openRef.current = true
    setOpen(true)
    setNavigationError(null)
    void refreshEvidence()
    const request = requestSequence.current
    void getAssessmentConfiguration(organizationId, assessmentId).then(result => {
      if (request !== requestSequence.current || !openRef.current ||
        result.organizationId !== organizationId || result.assessmentId !== assessmentId) return
      setAssessorLabels(new Map(result.assessors.map(item => [item.userId, item.displayName])))
    }).catch(() => { /* Canonical assignment IDs remain available; no unauthorized directory fallback. */ })
  }
  const handleClose = () => {
    openRef.current = false
    requestSequence.current++
    bridge.cancel()
    setOpen(false)
    setFiltersOpen(false)
  }
  const handleNavigate = useCallback((id: string | null) => {
    setNavigationError(null)
    setNavigating(true)
    void bridge.navigate(readProjection, id, section === 'requirements', selection => {
      const url = assessmentControlMapRequirementsUrl(window.location.href, selection)
      window.history.pushState(window.history.state, '', url)
      openSection('requirements')
    }).then(() => {
      if (openRef.current) { openRef.current = false; setOpen(false); setFiltersOpen(false) }
    }).catch(error => {
      if (openRef.current) setNavigationError(error instanceof Error ? error.message : 'Unable to navigate to this Requirement.')
    }).finally(() => { if (projectionRef.current) setNavigating(false) })
  }, [bridge, readProjection, section, openSection])

  const handleFocusFamily = useCallback((id: string | null) => {
    if (id && !readProjection().families.some(item => item.assessmentFrameworkNodeId === id)) return
    setFitToView(false)
    setPresentation(current => focusAssessmentControlMapDomainForView(current, id))
  }, [readProjection])
  const handleFocusControl = useCallback((id: string) => {
    const current = readProjection()
    const control = current.controls.find(item => item.assessmentFrameworkNodeId === id)
    if (!control) return
    setFitToView(false)
    setPresentation(state => ({ ...state, level: 'objectives',
      focusedFamilyAssessmentNodeId: control.familyAssessmentNodeId,
      focusedControlAssessmentNodeId: id, hoveredControlAssessmentNodeId: id }))
  }, [readProjection])
  const handleSelectControl = useCallback((id: string) => {
    const control = readProjection().controls.find(item => item.assessmentFrameworkNodeId === id)
    if (!control) return
    // Map selection is presentation state, never an Assessment navigation action.
    setPresentation(state => selectAssessmentControlMapControlForView(state, control))
  }, [readProjection])
  const handlePreviewControl = useCallback((id: string) => {
    setPresentation(state => state.hoveredControlAssessmentNodeId === id
      ? state : { ...state, hoveredControlAssessmentNodeId: id })
  }, [])
  const handleLevel = (level: AssessmentControlMapLevel) => {
    setFitToView(false)
    setPresentation(current => setAssessmentControlMapLevelForView(current, level, projection))
  }

  return <AssessmentControlMapBridgeContext.Provider value={bridge}>
    {children}
    {permitted ? <AssessmentControlMapLauncher onOpen={projection ? handleOpen : () => setOpen(true)} /> : null}
    {projection ? <AssessmentControlMapShell open={open} projection={projection} presentation={presentation}
      fitOverview={fitToView} availableVisualizations={['orbital', 'half-bubble', 'swimlane']} evidenceAvailable={evidence.status === 'ready'}
      activeFilterCount={assessmentControlMapActiveFilterCount(presentation.filters)}
      onClose={handleClose} onLevelChange={handleLevel}
      onVisualizationChange={visualization => {
        if (visualization === 'swimlane') {
          const firstVisit = !hasVisitedSwimlane.current
          hasVisitedSwimlane.current = true
          setFitToView(false)
          setPresentation(current => enterAssessmentControlMapSwimlane(current, firstVisit))
          return
        }
        if (visualization !== 'orbital' && visualization !== 'half-bubble') return
        const firstVisit = visualization === 'half-bubble' && !hasVisitedHalfBubble.current
        if (visualization === 'half-bubble') hasVisitedHalfBubble.current = true
        if (firstVisit) setFitToView(false)
        setPresentation(current => enterAssessmentControlMapVisualization(current, visualization, firstVisit))
      }}
      onDisplayModeChange={displayMode => setPresentation(current => ({ ...current, displayMode }))}
      onSearchChange={search => setPresentation(current => ({ ...current, search }))}
      onOpenFilters={() => setFiltersOpen(current => !current)}
      onResetView={() => { setFitToView(false); setPresentation(resetAssessmentControlMapForView) }}
      onFitToView={() => setFitToView(true)}
      onZoomChange={zoomPercent => {
        setFitToView(false)
        setPresentation(current => ({ ...current, zoomPercent: normalizeAssessmentControlMapZoom(zoomPercent) }))
      }}
      onOpenAssessmentObjectives={() => handleNavigate(
        presentation.focusedControlAssessmentNodeId ?? projection.currentLocation?.controlAssessmentNodeId ?? null)}>
      {evidence.status !== 'ready' ? <Alert severity={evidence.status === 'unavailable' ? 'warning' : 'info'}
        sx={{ mx: 2, mt: 2 }}
        action={evidence.status === 'unavailable' ? <Button onClick={() => void refreshEvidence()}>Retry</Button> : undefined}>
        {evidence.status === 'unavailable'
          ? 'Evidence Request status is unavailable. Trending remains usable; no empty or partial request result is being treated as complete.'
          : 'Loading all authorized Evidence Request pages...'}
      </Alert> : null}
      {presentation.filters.openTasks !== 'any' && projection.openTasksAvailable !== true
        ? <Alert severity="warning" sx={{ mx: 2, mt: 2 }} data-testid="control-map-open-tasks-unavailable">
          Open-task filtering is unavailable for this execution snapshot. No unknown task count is treated as zero.
          Clear filters or refresh the Assessment.
        </Alert> : null}
      {navigationError ? <Alert severity="warning" sx={{ mx: 2, mt: 2 }}>{navigationError}</Alert> : null}
      {navigating ? <Alert severity="info" sx={{ mx: 2, mt: 2 }}>Checking Objective saves before navigation...</Alert> : null}
      {filtersOpen ? <Box sx={{ flexShrink: 0,
        maxHeight: presentation.visualization !== 'orbital' ? 'min(180px, 28dvh)' : 'none',
        overflowY: 'auto', overflowAnchor: 'none' }}>
        <AssessmentControlMapFilters projection={projection} value={presentation.filters}
          assessorLabels={assessorLabels} evidenceAvailable={evidence.status === 'ready'}
          onChange={filters => {
            setFitToView(false)
            setPresentation(current => filterAssessmentControlMapForView(current, filters, projection))
          }}
          onClose={() => setFiltersOpen(false)} />
      </Box> : null}
      <Box data-map-diagram-host="true" aria-busy={navigating} sx={{ pointerEvents: navigating ? 'none' : 'auto' }}>
        <AssessmentControlMapDiagram projection={projection} onLevelChange={handleLevel} presentation={presentation}
          evidenceAvailable={evidence.status === 'ready'} evidenceRequests={evidence.status === 'ready' ? evidence.items : null}
          nowUtc={nowUtc} fitToView={fitToView}
          onFocusFamily={handleFocusFamily} onFocusControl={handleFocusControl}
          onPreviewControl={handlePreviewControl} onSelectControl={handleSelectControl} onNavigate={handleNavigate} />
      </Box>
    </AssessmentControlMapShell> : <Dialog open={open && permitted} onClose={handleClose}>
      <DialogTitle>Control Map unavailable</DialogTitle>
      <DialogContent><Stack spacing={2}>
        <Alert severity="warning">{projectionResult.error}</Alert>
        <Button onClick={handleClose}>Return to Assessment</Button>
      </Stack></DialogContent>
    </Dialog>}
  </AssessmentControlMapBridgeContext.Provider>
}

export default function AssessmentControlMapWorkspaceBoundary({ children }: { children: ReactNode }) {
  const { context } = useArtySession()
  const { organizationId, assessmentId, execution, workspace, permissionContext } = useAssessmentWorkspace()
  const permitted = context?.targetOrganizationId === organizationId &&
    hasPermission(context?.permissions, artyPermissions.assessmentView) &&
    canAccessAssessmentWorkspaceSection(permissionContext, 'requirements') &&
    execution.assessmentId === assessmentId && workspace.assessmentId === assessmentId
  // All resolved security-context changes discard the previous map session, including actor/grant changes.
  const key = JSON.stringify([organizationId, assessmentId, execution.frameworkVersionId, context])
  const openTasksPermitted = permitted &&
    canReadAssessmentControlMapOpenTasks(execution, context?.permissions)
  return <ControlMapSession key={key} permitted={permitted}
    openTasksPermitted={openTasksPermitted}>{children}</ControlMapSession>
}
