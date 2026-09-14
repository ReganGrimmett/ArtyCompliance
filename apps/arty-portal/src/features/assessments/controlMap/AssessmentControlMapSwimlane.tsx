import { memo, useId, useLayoutEffect, useMemo, useRef, useState, type KeyboardEvent } from 'react'
import {
  Alert, Box, Button, ButtonBase, Chip, IconButton, Menu, MenuItem, Stack, TextField, Typography, useMediaQuery, useTheme,
} from '@mui/material'
import MoreHorizRoundedIcon from '@mui/icons-material/MoreHorizRounded'
import AccountTreeRoundedIcon from '@mui/icons-material/AccountTreeRounded'
import type { AssessmentControlMapProjection, AssessmentControlMapStatus } from './assessmentControlMapModel'
import type { AssessmentControlMapPresentationState } from './assessmentControlMapState'
import {
  assessmentControlMapEvidencePattern, assessmentControlMapStatusTone, type AssessmentControlMapMatches,
} from './assessmentControlMapQuery'
import {
  buildAssessmentControlMapSwimlanes, swimlaneDimensions, type AssessmentControlMapLane, type SwimlaneEvidenceRecord,
} from './assessmentControlMapSwimlaneModel'
import { buildSwimlaneRowExtents, swimlaneRevealOffset, visibleSwimlaneRows } from './assessmentControlMapSwimlaneWindow'
import { requirementStatusLabel } from '../requirements/models/assessmentRequirementsExperienceModel'

type Props = {
  projection: AssessmentControlMapProjection
  presentation: AssessmentControlMapPresentationState
  matches: AssessmentControlMapMatches
  evidence: readonly SwimlaneEvidenceRecord[] | null
  evidenceAvailable: boolean
  fitToView: boolean
  onFocusFamily: (id: string | null) => void
  onPreviewControl: (id: string) => void
  onSelectControl: (id: string) => void
  onNavigate: (id: string) => void
}

type NodeProps = {
  id: string; label: string; accessibleLabel: string; status: AssessmentControlMapStatus
  statuses: readonly string[]; selected: boolean; current: boolean; muted: boolean
  mode: AssessmentControlMapPresentationState['displayMode']; evidenceAvailable: boolean
  zoom: number; objective?: boolean; onPreview: () => void; onSelect: () => void
}

/** The pointer target never changes dimensions on hover. The visual circle alone magnifies. */
const SwimlaneNode = memo(function SwimlaneNode({
  id, label, accessibleLabel, status, statuses, selected, current, muted, mode, evidenceAvailable, zoom,
  objective = false, onPreview, onSelect,
}: NodeProps) {
  const theme = useTheme()
  const prefix = useId().replace(/[^a-zA-Z0-9_-]/g, '')
  const dimensions = swimlaneDimensions(zoom)
  const tone = assessmentControlMapStatusTone(status)
  const fill = muted || tone === 'neutral' || mode === 'evidence'
    ? theme.palette.grey[500] : theme.palette[tone].main
  const pattern = assessmentControlMapEvidencePattern(statuses)
  const evidence = evidenceAvailable && mode !== 'trending' && pattern.kind !== 0
  const diameter = objective ? Math.max(28, dimensions.node - 8) : dimensions.node
  const surface = diameter + 14
  const center = surface / 2
  return <ButtonBase disableRipple
    data-swimlane-node={id} data-node-kind={objective ? 'objective' : 'control'}
    data-node-id={id} data-muted={muted ? 'true' : 'false'}
    aria-label={accessibleLabel} aria-pressed={objective ? undefined : selected}
    aria-current={current ? 'location' : undefined} title={accessibleLabel}
    onPointerEnter={onPreview} onFocus={onPreview} onClick={onSelect}
    sx={{
      flex: '0 0 auto', display: 'inline-flex', flexDirection: 'column', justifyContent: 'center',
      position: 'relative', minWidth: dimensions.hit, minHeight: 72, px: 1, py: .75,
      borderRadius: 1, color: 'text.primary',
      '& .swimlane-dot': { transformOrigin: 'center', transformBox: 'fill-box', transition: 'transform 140ms ease' },
      '&:hover .swimlane-dot, &.Mui-focusVisible .swimlane-dot': { transform: 'scale(1.12)' },
      '&.Mui-focusVisible, &:focus-visible': { outline: '3px solid', outlineColor: 'primary.main', outlineOffset: -1 },
      '@media (prefers-reduced-motion: reduce)': { '& .swimlane-dot': { transition: 'none' } },
    }}>
    <svg width={surface} height={surface} viewBox={`0 0 ${surface} ${surface}`} aria-hidden="true">
      {evidence ? <defs>
        <pattern id={prefix} width={pattern.spacing} height={pattern.spacing} patternUnits="userSpaceOnUse">
          <g stroke={theme.palette.getContrastText(fill)} strokeWidth="1.5">
            {pattern.kind === 1 ? <path d={`M0 ${pattern.spacing} L${pattern.spacing} 0`} /> : null}
            {pattern.kind === 2 ? <path d={`M2 0 V${pattern.spacing}`} /> : null}
            {pattern.kind === 3 ? <circle cx="3" cy="3" r="1.4" fill={theme.palette.getContrastText(fill)} /> : null}
            {pattern.kind === 4 ? <path d={`M0 0 L${pattern.spacing} ${pattern.spacing} M0 ${pattern.spacing} L${pattern.spacing} 0`} /> : null}
            {pattern.kind === 5 ? <path d={`M0 3 H${pattern.spacing} M0 6 H${pattern.spacing}`} /> : null}
          </g>
        </pattern>
      </defs> : null}
      {current ? <circle data-swimlane-current-ring cx={center} cy={center} r={diameter / 2 + 6}
        fill="none" stroke={theme.palette.text.primary} strokeDasharray="3 3" strokeWidth="1.8" /> : null}
      {selected ? <circle data-swimlane-selection-ring cx={center} cy={center} r={diameter / 2 + 3}
        fill="none" stroke={theme.palette.primary.main} strokeWidth="2.5" /> : null}
      <g className="swimlane-dot">
        <circle data-node-surface cx={center} cy={center} r={diameter / 2} fill={fill}
          stroke={theme.palette.divider} strokeWidth="1" />
        {evidence ? <circle data-evidence-pattern={pattern.key}
          cx={center} cy={center} r={diameter / 2} fill={`url(#${prefix})`} /> : null}
      </g>
    </svg>
    <Typography component="span" data-swimlane-label sx={{
      display: 'block', whiteSpace: 'nowrap', fontSize: dimensions.label, fontWeight: 650,
      lineHeight: 1.4, textAlign: 'center', color: muted ? 'text.secondary' : 'text.primary',
    }}>{label}</Typography>
  </ButtonBase>
})

function nodeDescription(code: string, family: string, status: AssessmentControlMapStatus, objectives: number, requests: readonly string[]) {
  return `Control ${code}, ${family}, ${requirementStatusLabel(status)}, ${objectives} Objectives${
    requests.length ? `, Evidence Requests: ${requests.join(', ')}` : ''}`
}

export default function AssessmentControlMapSwimlane({
  projection, presentation, matches, evidence, evidenceAvailable, fitToView,
  onFocusFamily, onPreviewControl, onSelectControl, onNavigate,
}: Props) {
  const mobile = useMediaQuery('(max-width:599px)')
  const viewport = useRef<HTMLDivElement | null>(null)
  const pendingFocus = useRef<string | null>(null)
  const [measurement, setMeasurement] = useState({ top: 0, height: 600 })
  const [activeRow, setActiveRow] = useState<number | null>(null)
  const [expanded, setExpanded] = useState<ReadonlySet<string>>(new Set())
  const [menu, setMenu] = useState<{ anchor: HTMLElement; id: string } | null>(null)
  const [jumpId, setJumpId] = useState('')
  const dimensions = swimlaneDimensions(presentation.zoomPercent)
  const model = useMemo(() => {
    try { return { value: buildAssessmentControlMapSwimlanes(projection, matches,
      presentation.focusedFamilyAssessmentNodeId, evidence), error: null } }
    catch { return { value: null, error: 'Swimlane cannot display this Assessment snapshot safely. Refresh the workspace.' } }
  }, [projection, matches, presentation.focusedFamilyAssessmentNodeId, evidence])
  const lanes = model.value?.lanes ?? []
  const rowHeight = (lane: AssessmentControlMapLane) => presentation.level === 'families' ? 154
    : presentation.level === 'objectives' || expanded.has(lane.family.assessmentFrameworkNodeId)
      ? Math.max(184, dimensions.node + dimensions.label + 112)
      : Math.max(140, dimensions.node + dimensions.label + 54)
  const heights = lanes.map(lane => rowHeight(lane) + (lane.focused ? 10 : 0))
  const extentKey = heights.join(',')
  const rows = useMemo(() => buildSwimlaneRowExtents(
    extentKey ? extentKey.split(',').map(Number) : [],
  ), [extentKey])
  const visible = visibleSwimlaneRows(rows, measurement.top, measurement.height, activeRow)
  const visibleKey = visible.map(row => row.index).join(',')
  const focusIndex = lanes.findIndex(lane => lane.focused)
  const focusTop = focusIndex < 0 ? 0 : rows[focusIndex]?.top ?? 0
  const focusedFamilyId = presentation.focusedFamilyAssessmentNodeId

  useLayoutEffect(() => {
    const element = viewport.current
    if (!element) return
    let frame: number | null = null
    const measure = () => {
      frame = null
      const next = { top: element.scrollTop, height: element.clientHeight }
      if (next.height > 0) setMeasurement(current =>
        current.top === next.top && current.height === next.height ? current : next)
    }
    const schedule = () => { if (frame === null) frame = requestAnimationFrame(measure) }
    const observer = new ResizeObserver(schedule)
    observer.observe(element)
    element.addEventListener('scroll', schedule, { passive: true })
    schedule()
    return () => {
      observer.disconnect(); element.removeEventListener('scroll', schedule)
      if (frame !== null) cancelAnimationFrame(frame)
    }
  }, [mobile])

  useLayoutEffect(() => {
    // A deliberate focus/level change can scroll; hovering or status refresh cannot.
    const frame = requestAnimationFrame(() => {
      if (viewport.current) viewport.current.scrollTop = focusTop
    })
    return () => cancelAnimationFrame(frame)
  }, [focusedFamilyId, presentation.level, focusTop])

  useLayoutEffect(() => {
    if (!fitToView) return
    const frame = requestAnimationFrame(() => {
      const element = viewport.current
      if (!element) return
      element.querySelectorAll<HTMLElement>('[data-swimlane-rail]').forEach(rail => { rail.scrollLeft = 0 })
    })
    return () => cancelAnimationFrame(frame)
  }, [fitToView])

  useLayoutEffect(() => {
    if (!pendingFocus.current) return
    const id = pendingFocus.current
    const target = Array.from(viewport.current?.querySelectorAll<HTMLButtonElement>('[data-swimlane-family-button]') ?? [])
      .find(item => item.dataset.swimlaneFamilyButton === id)
    if (target) { pendingFocus.current = null; target.focus({ preventScroll: true }) }
  }, [visibleKey, activeRow])

  function jumpTo(id: string, keyboard = false) {
    const index = lanes.findIndex(lane => lane.family.assessmentFrameworkNodeId === id)
    const row = rows[index]
    const element = viewport.current
    if (!row || !element) return
    if (keyboard) pendingFocus.current = id
    setActiveRow(index)
    setJumpId(id)
    element.scrollTop = row.top
    setMeasurement(current => ({ ...current, top: element.scrollTop }))
  }
  function reveal(target: HTMLElement, rowIndex: number) {
    setActiveRow(rowIndex)
    const element = viewport.current
    const row = rows[rowIndex]
    if (!element || !row) return
    element.scrollTop = swimlaneRevealOffset(element.scrollTop, element.clientHeight, row.top, row.height)
    const rail = target.closest<HTMLElement>('[data-swimlane-rail]')
    if (rail) {
      const a = rail.getBoundingClientRect()
      const b = target.getBoundingClientRect()
      rail.scrollLeft = swimlaneRevealOffset(rail.scrollLeft, rail.clientWidth,
        b.left - a.left - rail.clientLeft + rail.scrollLeft, b.width)
    }
  }
  function keyboard(event: KeyboardEvent<HTMLElement>, rowIndex: number) {
    const direction = event.key === 'ArrowDown' ? 1 : event.key === 'ArrowUp' ? -1 : 0
    if (direction || (event.ctrlKey && (event.key === 'Home' || event.key === 'End'))) {
      const index = direction ? Math.max(0, Math.min(lanes.length - 1, rowIndex + direction))
        : event.key === 'Home' ? 0 : lanes.length - 1
      const lane = lanes[index]
      if (lane) { event.preventDefault(); jumpTo(lane.family.assessmentFrameworkNodeId, true) }
      return
    }
    if (!['ArrowLeft', 'ArrowRight', 'Home', 'End'].includes(event.key)) return
    const target = event.target
    if (!(target instanceof HTMLElement)) return
    const rail = target.closest('[data-swimlane-rail]')
    if (!rail) return
    const items = Array.from(rail.querySelectorAll<HTMLElement>('[data-swimlane-node]'))
    const index = items.indexOf(target.closest<HTMLElement>('[data-swimlane-node]') ?? target)
    const next = event.key === 'Home' ? 0 : event.key === 'End' ? items.length - 1
      : Math.max(0, Math.min(items.length - 1, index + (event.key === 'ArrowRight' ? 1 : -1)))
    if (items[next]) {
      event.preventDefault(); items[next]!.focus({ preventScroll: true }); reveal(items[next]!, rowIndex)
    }
  }
  function requestLabel(value: number | null) {
    return value === null ? 'Evidence Requests unavailable' : `${value} outstanding Evidence Requests`
  }
  function controlNodes(lane: AssessmentControlMapLane, objectives: boolean) {
    return lane.controls.map(control => {
      const id = control.assessmentFrameworkNodeId
      const muted = lane.muted || !matches.controlIds.has(id)
      const controlButton = <SwimlaneNode id={id} label={control.shortCode || control.code}
        accessibleLabel={nodeDescription(control.shortCode || control.code, lane.family.title, control.status,
          control.objectiveCount, evidenceAvailable ? control.evidenceRequestStatuses : [])}
        status={control.status} statuses={control.evidenceRequestStatuses}
        selected={presentation.focusedControlAssessmentNodeId === id}
        current={projection.currentLocation?.controlAssessmentNodeId === id}
        muted={muted} mode={presentation.displayMode} evidenceAvailable={evidenceAvailable}
        zoom={presentation.zoomPercent} onPreview={() => onPreviewControl(id)} onSelect={() => onSelectControl(id)} />
      if (!objectives) return <Box key={id} sx={{ flex: '0 0 auto' }}>{controlButton}</Box>
      return <Stack key={id} data-swimlane-control-group={id} spacing={.5}
        sx={{ flex: '0 0 auto', px: 1, alignItems: 'flex-start', borderRight: '1px solid', borderColor: 'divider' }}>
        <Button sx={{ whiteSpace: 'nowrap', fontWeight: 700, minHeight: 36 }} onClick={() => onSelectControl(id)}
          aria-label={`Select Control ${control.shortCode || control.code}`}>{control.shortCode || control.code}</Button>
        <Stack direction="row" spacing={.5}>
          {(lane.objectivesByControl.get(id) ?? []).map(objective =>
            <SwimlaneNode key={objective.assessmentFrameworkNodeId} id={objective.assessmentFrameworkNodeId}
              label={objective.shortCode || objective.code}
              accessibleLabel={`Objective ${objective.code}, ${objective.title}, ${requirementStatusLabel(objective.status)}`}
              status={objective.status} statuses={control.evidenceRequestStatuses} selected={false}
              current={projection.currentLocation?.objectiveAssessmentNodeId === objective.assessmentFrameworkNodeId}
              muted={muted || !matches.objectiveIds.has(objective.assessmentFrameworkNodeId)}
              mode={presentation.displayMode} evidenceAvailable={evidenceAvailable}
              zoom={presentation.zoomPercent} objective
              onPreview={() => onPreviewControl(id)} onSelect={() => onNavigate(objective.assessmentFrameworkNodeId)} />,
          )}
          {(lane.objectivesByControl.get(id) ?? []).length === 0
            ? <Typography variant="body2" sx={{ p: 1 }}>No Objectives</Typography> : null}
        </Stack>
      </Stack>
    })
  }

  if (model.error) return <Alert severity="warning">{model.error}</Alert>
  if (!lanes.length) return <Alert severity="info">No authorized Families are present in this Assessment snapshot.</Alert>

  return <Box data-testid="assessment-control-map-swimlane-matrix"
    sx={{ height: mobile ? 'auto' : '100%', minHeight: 0, minWidth: 0, display: 'flex', flexDirection: 'column' }}>
    <Stack direction="row" useFlexGap spacing={1} sx={{ p: 1, flexWrap: 'wrap', alignItems: 'center', flexShrink: 0 }}>
      {!mobile ? <TextField select size="small" label="Jump to Family" value={lanes.some(lane => lane.family.assessmentFrameworkNodeId === jumpId) ? jumpId : ''}
        sx={{ minWidth: 190, flex: '1 1 220px', maxWidth: 360 }}
        onChange={event => jumpTo(event.target.value)}>
        <MenuItem value="">Choose a Family</MenuItem>
        {lanes.map(lane => <MenuItem key={lane.family.assessmentFrameworkNodeId} value={lane.family.assessmentFrameworkNodeId}>
          {lane.family.code} {lane.family.title}
        </MenuItem>)}
      </TextField> : null}
      <Typography variant="body2" color="text.secondary">
        {requestLabel(model.value?.outstandingRequestCount ?? null)}
        {model.value?.unlinkedRequestCount ? ` (${model.value.unlinkedRequestCount} not linked to a Control)` : ''}
      </Typography>
    </Stack>
    {mobile ? <Stack spacing={1} aria-label="Swimlane mobile hierarchy">
      {lanes.map(lane => <Box component="details" key={lane.family.assessmentFrameworkNodeId}
        open={lane.focused || expanded.has(lane.family.assessmentFrameworkNodeId)} sx={{ borderTop: '1px solid', borderColor: 'divider' }}>
        <Box component="summary" sx={{ p: 1.5, fontWeight: 700, cursor: 'pointer' }}>
          {lane.family.code} {lane.family.title} ({lane.family.controlCount} Controls)
        </Box>
        {lane.controls.map(control => <Stack key={control.assessmentFrameworkNodeId} spacing={1} sx={{ p: 1 }}>
          <Button variant="outlined" onFocus={() => onPreviewControl(control.assessmentFrameworkNodeId)}
            onClick={() => onSelectControl(control.assessmentFrameworkNodeId)} sx={{ justifyContent: 'flex-start', textAlign: 'left' }}>
            {control.code} {control.title}
          </Button>
          <Typography variant="body2">{requirementStatusLabel(control.status)}</Typography>
          <Button onClick={() => onNavigate(control.assessmentFrameworkNodeId)}>Go to Objectives</Button>
          {presentation.level === 'objectives' ? (lane.objectivesByControl.get(control.assessmentFrameworkNodeId) ?? []).map(objective =>
            <Button key={objective.assessmentFrameworkNodeId} onClick={() => onNavigate(objective.assessmentFrameworkNodeId)}>
              {objective.shortCode} {objective.title}
            </Button>) : null}
        </Stack>)}
      </Box>)}
    </Stack> : <Box ref={viewport} data-testid="assessment-control-map-swimlane-canvas" role="list"
      aria-label="Swimlane Control Matrix" tabIndex={0} sx={{
        flex: '1 1 0', minHeight: 0, minWidth: 0, overflowY: 'auto', overflowX: 'hidden',
        scrollbarGutter: 'stable', overflowAnchor: 'none', overscrollBehavior: 'contain',
      }}>
      <Box sx={{ height: rows.at(-1)?.bottom ?? 0, position: 'relative', minWidth: 0 }}>
        {visible.map(row => {
          const lane = lanes[row.index]!
          const id = lane.family.assessmentFrameworkNodeId
          const objectives = presentation.level === 'objectives' || expanded.has(id)
          return <Box key={id} component="section" role="listitem" aria-posinset={row.index + 1} aria-setsize={lanes.length}
            data-swimlane-family-id={id} data-muted={lane.muted ? 'true' : 'false'}
            data-focused={lane.focused ? 'true' : 'false'}
            data-current-family={projection.currentLocation?.familyAssessmentNodeId === id ? 'true' : 'false'}
            onKeyDown={event => keyboard(event, row.index)}
            onFocusCapture={event => reveal(event.target as HTMLElement, row.index)}
            sx={{
              position: 'absolute', top: row.top, left: 0, right: 0, height: row.height, boxSizing: 'border-box',
              display: 'grid', gridTemplateColumns: 'clamp(132px, 23%, 224px) minmax(0, 1fr) 36px',
              alignItems: 'stretch', borderBottom: '1px solid', borderColor: 'divider',
              bgcolor: lane.focused ? 'action.selected' : lane.muted ? 'action.hover' : 'background.paper',
              borderLeft: lane.focused ? '3px solid' : '3px solid transparent',
              borderLeftColor: lane.focused ? 'primary.main' : 'transparent',
            }}>
            <Box data-swimlane-family-identity sx={{ p: 1, display: 'flex', flexDirection: 'column', justifyContent: 'center', minWidth: 0 }}>
              <Button data-swimlane-family-button={id} aria-pressed={lane.focused}
                aria-label={`Focus Family ${lane.family.code} ${lane.family.title}`} title={`${lane.family.code} ${lane.family.title}`}
                onClick={() => onFocusFamily(lane.focused ? null : id)}
                startIcon={<AccountTreeRoundedIcon fontSize="small" />}
                sx={{ justifyContent: 'flex-start', textTransform: 'none', textAlign: 'left', px: .5,
                  fontSize: 15, fontWeight: 750, color: 'text.primary', lineHeight: 1.3, overflowWrap: 'anywhere',
                  '@media (max-width:1199px)': { '& .MuiButton-startIcon': { display: 'none' } } }}>
                <Box component="span" sx={{ display: '-webkit-box', WebkitBoxOrient: 'vertical',
                  WebkitLineClamp: 3, overflow: 'hidden', textAlign: 'left' }}>{lane.family.title}</Box>
              </Button>
              <Typography variant="body2" color="text.secondary" sx={{ mt: .25 }}>
                {lane.family.code} | {lane.family.controlCount} Controls
              </Typography>
              <Typography variant="body2" color="text.secondary">{lane.family.progressPercent}% complete</Typography>
            </Box>
            {presentation.level === 'families' ? <Stack data-swimlane-summary={id} spacing={.5}
              sx={{ justifyContent: 'center', minWidth: 0, overflow: 'auto', p: 1 }}>
              <Typography variant="body2">{lane.family.objectiveCount} Objectives | {requestLabel(lane.outstandingRequestCount)}</Typography>
              <Stack direction="row" useFlexGap spacing={.5} sx={{ flexWrap: 'wrap' }}>
                {lane.statusCounts.map(item => <Chip size="small" key={item.status}
                  label={`${requirementStatusLabel(item.status)}: ${item.count}`} variant="outlined" />)}
              </Stack>
            </Stack> : <Box data-swimlane-rail={id} role="group" aria-label={`${lane.family.code} Control rail`}
              sx={{ minWidth: 0, overflowX: 'auto', overflowY: 'hidden', scrollbarGutter: 'stable',
                overscrollBehaviorX: 'contain', display: 'flex', alignItems: 'center' }}>
              <Stack direction="row" spacing={0} sx={{ width: 'max-content', minWidth: '100%', position: 'relative',
                gap: `${dimensions.gap + (lane.focused ? 2 : 0)}px`, px: 1, alignItems: 'center',
                '&::before': !objectives ? { content: '""', position: 'absolute', top: `${(dimensions.node + 14) / 2 + 6}px`,
                  left: 12, right: 12, height: '2px', bgcolor: 'divider' } : {},
              }}>
                {controlNodes(lane, objectives)}
                {!lane.controls.length ? <Typography variant="body2" sx={{ p: 2 }}>No Controls in this Family.</Typography> : null}
              </Stack>
            </Box>}
            {presentation.level === 'controls' ? <IconButton size="small" aria-label={`Actions for Family ${lane.family.code}`}
              aria-haspopup="menu" onClick={event => setMenu({ anchor: event.currentTarget, id })}
              sx={{ alignSelf: 'start', mt: 1, mr: .5 }}><MoreHorizRoundedIcon /></IconButton> : null}
          </Box>
        })}
      </Box>
    </Box>}
    <Menu anchorEl={menu?.anchor ?? null} open={menu !== null} onClose={() => setMenu(null)}>
      <MenuItem disabled={presentation.level === 'families' || presentation.level === 'objectives'}
        onClick={() => {
          if (menu) {
            const next = new Set(expanded)
            if (next.has(menu.id)) next.delete(menu.id); else next.add(menu.id)
            setExpanded(next)
          }
          setMenu(null)
        }}>{menu && expanded.has(menu.id) ? 'Collapse lane Objectives' : 'Expand lane Objectives'}</MenuItem>
    </Menu>
  </Box>
}
