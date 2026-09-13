import { memo, useId, useLayoutEffect, useMemo, useRef, useState } from 'react'
import {
  Alert, Box, Button, Chip, MenuItem, Paper, Stack, TextField, Typography, useMediaQuery, useTheme,
} from '@mui/material'
import type { AssessmentControlMapProjection, AssessmentControlMapStatus } from './assessmentControlMapModel'
import type { AssessmentControlMapPresentationState } from './assessmentControlMapState'
import { assessmentControlMapAspect, assessmentControlMapViewport, buildAssessmentControlMapOrbitalLayout, type OrbitalNode } from './assessmentControlMapOrbitalLayout'
import {
  assessmentControlMapEvidencePattern, assessmentControlMapStatusTone, queryAssessmentControlMap,
} from './assessmentControlMapQuery'
import AssessmentControlMapPreview from './AssessmentControlMapPreview'
import { requirementStatusLabel } from '../requirements/models/assessmentRequirementsExperienceModel'

type Props = {
  projection: AssessmentControlMapProjection
  presentation: AssessmentControlMapPresentationState
  evidenceAvailable: boolean
  fitToView?: boolean
  nowUtc: number
  onFocusFamily: (id: string | null) => void
  onFocusControl: (id: string) => void
  onPreviewControl: (id: string) => void
  onNavigate: (id: string) => void
  onSelectControl?: (id: string) => void
}
type Pattern = ReturnType<typeof assessmentControlMapEvidencePattern>
function PatternDefinition({ id, value }: { id: string; value: Pattern }) {
  return <pattern id={id} width={value.spacing} height={value.spacing} patternUnits="userSpaceOnUse">
    {value.kind === 1 ? <path d={`M0 ${value.spacing} L${value.spacing} 0`} /> : null}
    {value.kind === 2 ? <path d={`M2 0 V${value.spacing}`} /> : null}
    {value.kind === 3 ? <circle cx="3" cy="3" r="1.4" fill="currentColor" /> : null}
    {value.kind === 4 ? <path d={`M0 0 L${value.spacing} ${value.spacing} M0 ${value.spacing} L${value.spacing} 0`} /> : null}
    {value.kind === 5 ? <path d={`M0 3 H${value.spacing} M0 6 H${value.spacing}`} /> : null}
  </pattern>
}
function wrap(value: string, width = 17) {
  const lines: string[] = []
  for (const word of value.split(/\s+/)) {
    const last = lines[lines.length - 1]
    if (last && last.length + word.length + 1 <= width) lines[lines.length - 1] = `${last} ${word}`
    else lines.push(word)
  }
  return lines
}

type CanvasProps = Omit<Props, 'presentation' | 'onFocusControl' | 'nowUtc'> & {
  level: AssessmentControlMapPresentationState['level']
  familyId: string | null
  controlId: string | null
  mode: AssessmentControlMapPresentationState['displayMode']
  zoom: number
  matches: ReturnType<typeof queryAssessmentControlMap>
}
const OrbitalCanvas = memo(function OrbitalCanvas({
  projection, level, familyId, controlId, mode, zoom, matches, evidenceAvailable, fitToView = false,
  onFocusFamily, onPreviewControl, onNavigate, onSelectControl = onPreviewControl,
}: CanvasProps) {
  const theme = useTheme()
  const reducedMotion = useMediaQuery('(prefers-reduced-motion: reduce)')
  const prefix = useId().replace(/[^a-zA-Z0-9_-]/g, '')
  const viewport = useRef<HTMLDivElement | null>(null)
  const [size, setSize] = useState({ width: 960, height: 560 })
  const [hovered, setHovered] = useState<string | null>(null)
  const [focused, setFocused] = useState<string | null>(null)
  const activeKey = hovered ?? focused
  const drag = useRef<{ pointerId: number; x: number; y: number; left: number; top: number } | null>(null)
  const [dragging, setDragging] = useState(false)
  useLayoutEffect(() => {
    const element = viewport.current
    if (!element) return
    const observer = new ResizeObserver(() => {
      const width = element.clientWidth
      const height = element.clientHeight
      if (width > 0 && height > 0)
        setSize(current => current.width === width && current.height === height ? current : { width, height })
    })
    observer.observe(element)
    return () => observer.disconnect()
  }, [])
  const layoutControlId = level === 'objectives' ? controlId : null
  const aspect = assessmentControlMapAspect(size)
  const layout = useMemo(() => buildAssessmentControlMapOrbitalLayout(
    projection, { level, familyId, controlId: layoutControlId }, aspect,
  ), [projection, level, familyId, layoutControlId, aspect])
  const dimensions = assessmentControlMapViewport(layout, size, zoom, fitToView)
  const scale = dimensions.scale

  useLayoutEffect(() => {
    const element = viewport.current
    if (!element) return
    const focal = layout.nodes.find(item => level === 'objectives'
      ? item.kind === 'control' && item.assessmentNodeId === layoutControlId
      : familyId ? item.kind === 'family' && item.assessmentNodeId === familyId : item.kind === 'framework')
    if (!focal || fitToView) { element.scrollTo({ left: 0, top: 0 }); return }
    element.scrollTo({
      left: Math.max(0, focal.x * scale - element.clientWidth / 2),
      top: Math.max(0, focal.y * scale - element.clientHeight / 2),
    })
  }, [layout, level, layoutControlId, familyId, scale, fitToView, size.width, size.height])

  const byKey = new Map(layout.nodes.map(item => [item.key, item]))
  const families = new Map(projection.families.map(item => [item.assessmentFrameworkNodeId, item]))
  const controls = new Map(projection.controls.map(item => [item.assessmentFrameworkNodeId, item]))
  const objectives = new Map(projection.objectives.map(item => [item.assessmentFrameworkNodeId, item]))
  const patterns = new Map<string, Pattern>()
  for (const item of [...projection.controls, ...projection.families]) {
    const pattern = assessmentControlMapEvidencePattern(item.evidenceRequestStatuses)
    if (pattern.kind) patterns.set(pattern.key, pattern)
  }
  const showEvidence = evidenceAvailable && mode !== 'trending'
  const fontSize = (item: OrbitalNode) =>
    item.kind === 'framework' ? 32 : item.kind === 'family' ? 26 : 24
  function details(node: OrbitalNode) {
    const id = node.assessmentNodeId
    const family = id ? families.get(id) : undefined
    const control = id ? controls.get(id) : undefined
    const objective = id ? objectives.get(id) : undefined
    const item = family ?? control ?? objective
    const statuses = family?.evidenceRequestStatuses ?? control?.evidenceRequestStatuses ??
      (objective ? controls.get(objective.controlAssessmentNodeId)?.evidenceRequestStatuses ?? [] : [])
    const pattern = assessmentControlMapEvidencePattern(statuses)
    const matched = !id || (node.kind === 'family' ? matches.familyIds.has(id)
      : node.kind === 'control' ? matches.controlIds.has(id) : matches.objectiveIds.has(id))
    const tone = assessmentControlMapStatusTone(item?.status ?? 'not-started')
    const palette = tone === 'neutral' || mode === 'evidence' || node.contextual ? null : theme.palette[tone]
    const fill = node.kind === 'framework' ? theme.palette.primary.main : palette?.main ?? theme.palette.grey[600]
    const current = projection.currentLocation
    const currentLocation = Boolean(id && [
      current?.familyAssessmentNodeId, current?.controlAssessmentNodeId, current?.objectiveAssessmentNodeId,
    ].includes(id))
    const selected = node.kind === 'control' && id === controlId
    const label = node.kind === 'framework' ? projection.scope.frameworkName
      : `${node.kind} ${item?.code ?? ''}, ${item?.title ?? ''}, ${requirementStatusLabel(item?.status ?? 'not-started')}${
        showEvidence && statuses.length ? `, Evidence Requests: ${statuses.join(', ')}` : ''}`
    const lines = node.kind === 'framework'
      ? [...wrap(projection.scope.frameworkName, 20), projection.scope.frameworkRevision,
        `${projection.metrics.objectiveCount} Objectives`]
      : node.kind === 'family'
        ? [family?.code ?? '', ...wrap(family?.title ?? '', 19), `${family?.controlCount ?? 0} Controls`]
        : [control?.shortCode ?? objective?.shortCode ?? '']
    return { fill, selected, currentLocation, label, lines, pattern, matched }
  }
  function emphasis(node: OrbitalNode) {
    const normal = node.kind === 'framework' ? 1.12 : node.kind === 'family' ? 1.28 : 1.65
    const contextual = node.contextual ? 3.125 : 1
    // Even Fit overview has a readable, magnified hover/focus target.
    return Math.max(normal * contextual, 18 / Math.max(.001, fontSize(node) * scale * (node.contextual ? .32 : 1)))
  }
  function graphics(node: OrbitalNode, enlarged = false) {
    const value = details(node)
    const contextualScale = node.contextual ? .32 : 1
    const textSize = fontSize(node) * contextualScale
    const rows = !enlarged && node.contextual
      ? node.kind === 'family' ? [families.get(node.assessmentNodeId ?? '')?.code ?? ''] : []
      : value.lines
    return <>
      {enlarged ? <circle r={node.radius + 10} fill={theme.palette.background.paper}
        stroke={theme.palette.primary.main} strokeWidth="3" vectorEffect="non-scaling-stroke" /> : null}
      {value.currentLocation ? <circle r={node.radius + 6} fill="none"
        stroke={theme.palette.text.primary} strokeWidth="2.5" strokeDasharray="5 3" vectorEffect="non-scaling-stroke" /> : null}
      {value.selected ? <circle r={node.radius + 11} fill="none" stroke={theme.palette.primary.main}
        strokeWidth="3" vectorEffect="non-scaling-stroke" /> : null}
      <circle data-node-surface="true" r={node.radius} fill={value.fill}
        stroke={theme.palette.background.paper} strokeWidth="2" vectorEffect="non-scaling-stroke" />
      {showEvidence && value.pattern.kind ? <circle r={node.radius}
        fill={`url(#${prefix}-${value.pattern.key})`} opacity=".33" /> : null}
      <text textAnchor="middle" fill={theme.palette.getContrastText(value.fill)} pointerEvents="none"
        fontFamily={theme.typography.fontFamily} fontWeight="650" fontSize={textSize}>
        {rows.map((line, index) => <tspan key={`${index}:${line}`} x="0"
          y={(index - (rows.length - 1) / 2) * textSize * 1.16 + textSize * .34}>{line}</tspan>)}
      </text>
    </>
  }
  const activeNode = activeKey ? byKey.get(activeKey) : undefined

  return <Box ref={viewport} data-testid="assessment-control-map-orbital-canvas"
    data-view-mode={fitToView ? 'fit' : 'readable'} data-render-scale={scale}
    role="region" tabIndex={0} aria-label="Control Map canvas. Drag the background to pan or use the scrollbars."
    onPointerDown={event => {
      if (event.button !== 0 || event.pointerType !== 'mouse' ||
          (event.target instanceof Element && event.target.closest('[data-node-id]'))) return
      const element = event.currentTarget
      drag.current = { pointerId: event.pointerId, x: event.clientX, y: event.clientY,
        left: element.scrollLeft, top: element.scrollTop }
      element.setPointerCapture(event.pointerId)
      setDragging(true)
      event.preventDefault()
    }}
    onPointerMove={event => {
      if (!drag.current) return
      event.currentTarget.scrollTo({
        left: drag.current.left - event.clientX + drag.current.x,
        top: drag.current.top - event.clientY + drag.current.y,
      })
    }}
    onPointerUp={event => {
      if (drag.current && event.currentTarget.hasPointerCapture(drag.current.pointerId))
        event.currentTarget.releasePointerCapture(drag.current.pointerId)
      drag.current = null
      setDragging(false)
    }}
    onPointerCancel={() => { drag.current = null; setDragging(false) }}
    sx={{ overflow: 'auto', height: 'clamp(460px,61vh,850px)', borderRadius: 2,
      cursor: dragging ? 'grabbing' : 'grab', overscrollBehavior: 'contain',
      '&:focus-visible': { outline: '2px solid', outlineColor: 'primary.main', outlineOffset: -2 } }}>
    <svg role="group" aria-label="Orbital Assessment hierarchy"
      viewBox={`0 0 ${layout.width} ${layout.height}`}
      width={dimensions.width} height={dimensions.height}
      style={{ display: 'block', width: dimensions.width, height: dimensions.height,
        maxWidth: 'none', marginInline: 'auto', marginBlock: Math.max(0, (size.height - dimensions.height) / 2), userSelect: dragging ? 'none' : undefined }}>
      <defs color={theme.palette.common.white} stroke="currentColor" strokeWidth="1" opacity=".3">
        {[...patterns.values()].map(pattern =>
          <PatternDefinition key={pattern.key} id={`${prefix}-${pattern.key}`} value={pattern} />)}
      </defs>
      <g stroke={theme.palette.divider} strokeWidth="1.5" fill="none" aria-hidden="true">
        {layout.links.map(link => {
          const from = byKey.get(link.from)!
          const to = byKey.get(link.to)!
          return <line key={`${link.from}/${link.to}`} x1={from.x} y1={from.y} x2={to.x} y2={to.y}
            vectorEffect="non-scaling-stroke" opacity={to.contextual ? .25 : .7} />
        })}
      </g>
      {layout.nodes.map(node => {
        const value = details(node)
        const id = node.assessmentNodeId
        const activate = () => {
          if (node.kind === 'framework') onFocusFamily(null)
          else if (node.kind === 'family' && id) onFocusFamily(id === familyId ? null : id)
          else if (node.kind === 'control' && id) onSelectControl(id)
          else if (id) onNavigate(id)
        }
        return <g key={node.key} role="button" tabIndex={0} aria-label={value.label}
          aria-current={value.currentLocation ? 'location' : undefined}
          aria-pressed={node.kind === 'control' ? value.selected : undefined}
          data-node-id={id ?? 'framework'} data-node-kind={node.kind}
          data-selected={value.selected ? 'true' : 'false'}
          data-muted={!value.matched || node.contextual ? 'true' : 'false'}
          onClick={activate}
          onMouseEnter={() => {
            setHovered(node.key)
            if (node.kind === 'control' && id) onPreviewControl(id)
          }}
          onMouseLeave={() => setHovered(current => current === node.key ? null : current)}
          onFocus={event => {
            setFocused(node.key)
            event.currentTarget.scrollIntoView({ block: 'nearest', inline: 'nearest' })
            if (node.kind === 'control' && id) onPreviewControl(id)
          }}
          onBlur={() => setFocused(current => current === node.key ? null : current)}
          onKeyDown={event => {
            if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); activate() }
          }}
          style={{ cursor: 'pointer', outline: 'none',
            opacity: value.matched ? node.contextual ? .4 : 1 : .22,
            transform: `translate(${node.x}px, ${node.y}px)`,
            transition: reducedMotion ? 'none' : 'transform 240ms ease, opacity 180ms ease' }}>
          <title>{value.label}</title>
          {graphics(node)}
          <circle r={node.radius * (activeKey === node.key ? emphasis(node) : 1)}
            fill="transparent" aria-hidden="true" />
        </g>
      })}
      {activeNode ? <g aria-hidden="true" pointerEvents="none" data-testid="control-map-hover-lens"
        data-hover-node-id={activeNode.assessmentNodeId ?? 'framework'}
        transform={`translate(${activeNode.x} ${activeNode.y})`}>
        <g style={{ transform: `scale(${emphasis(activeNode)})`,
          transition: reducedMotion ? 'none' : 'transform 160ms ease' }}>
          {graphics(activeNode, true)}
        </g>
      </g> : null}
    </svg>
  </Box>
})

export default function AssessmentControlMapOrbital({
  projection, presentation, evidenceAvailable, nowUtc, fitToView = false,
  onFocusFamily, onFocusControl, onPreviewControl, onNavigate, onSelectControl = onPreviewControl,
}: Props) {
  const mobile = useMediaQuery('(max-width:599px)')
  const matches = useMemo(() => queryAssessmentControlMap(
    projection, presentation.search, presentation.filters, nowUtc,
  ), [projection, presentation.search, presentation.filters, nowUtc])
  const controlId = presentation.focusedControlAssessmentNodeId ??
    projection.currentLocation?.controlAssessmentNodeId ?? null
  const familyId = presentation.level === 'families' ? null : presentation.focusedFamilyAssessmentNodeId
  const selectedFamily = projection.families.find(item => item.assessmentFrameworkNodeId === familyId)
  const overview = presentation.level === 'families' ||
    (!selectedFamily && !(presentation.level === 'objectives' && controlId))
  const previewId = presentation.focusedControlAssessmentNodeId ?? presentation.hoveredControlAssessmentNodeId ?? controlId
  const preview = !overview ? projection.controls.find(item => item.assessmentFrameworkNodeId === previewId &&
    (!selectedFamily || item.familyAssessmentNodeId === selectedFamily.assessmentFrameworkNodeId)) : undefined
  const evidencePatterns = [...new Map(projection.controls.map(control => {
    const pattern = assessmentControlMapEvidencePattern(control.evidenceRequestStatuses)
    return [pattern.key, pattern] as const
  })).values()].filter(pattern => pattern.kind)
  const legendPrefix = useId().replace(/[^a-zA-Z0-9_-]/g, '')
  const statusKeys = [...new Set(projection.objectives.map(item => item.status))]
  function statusColor(status: AssessmentControlMapStatus) {
    const tone = assessmentControlMapStatusTone(status)
    return tone === 'neutral' ? 'default' as const : tone
  }

  return <Box sx={{ p: { xs: 1.5, md: 2 }, minWidth: 0 }} data-testid="assessment-control-map-orbital">
    <Typography variant="body2" color="text.secondary" sx={{ mb: 1.5 }} role="status">
      {matches.objectiveIds.size} of {projection.metrics.objectiveCount} Objectives match.
      {' '}{overview ? 'Select a Domain to explore its Controls.' :
        'Hover or focus to enlarge. Click a Control to pin its Objectives here; the map stays open.'}
    </Typography>
    <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5}
      sx={{ mb: 1.5, alignItems: { sm: 'center' } }}>
      <Button onClick={() => onFocusFamily(null)} disabled={overview} sx={{ minHeight: 44 }}>
        All Domains
      </Button>
      <TextField select size="small" label="Map Domain" value={selectedFamily?.assessmentFrameworkNodeId ?? ''}
        sx={{ minWidth: { sm: 280 }, flex: { xs: 1, sm: '0 1 360px' } }}
        onChange={event => onFocusFamily(event.target.value || null)}>
        <MenuItem value="">All Domains</MenuItem>
        {projection.families.map(family => <MenuItem key={family.assessmentFrameworkNodeId}
          value={family.assessmentFrameworkNodeId}>{family.code} {family.title}</MenuItem>)}
      </TextField>
      <Typography variant="body2" color="text.secondary" data-testid="control-map-visible-scope">
        {overview ? `${projection.metrics.familyCount} Domains` :
          presentation.level === 'objectives' ? 'Selected Control Objectives' :
          `${selectedFamily?.controlCount ?? 0} Controls in ${selectedFamily?.title ?? 'this Domain'}`}
      </Typography>
    </Stack>
    {presentation.level === 'objectives' && !controlId ? <TextField select fullWidth
      label="Choose a Control for Sub Objectives" value="" sx={{ mb: 2 }}
      onChange={event => onFocusControl(event.target.value)}>
      {projection.controls.map(control => <MenuItem key={control.assessmentFrameworkNodeId}
        value={control.assessmentFrameworkNodeId}>{control.code} {control.title}</MenuItem>)}
    </TextField> : null}
    <Box sx={{
      display: 'grid', gap: 2, minWidth: 0, alignItems: 'start', gridTemplateColumns: 'minmax(0, 1fr)',
      '@media (min-width:1200px)': { gridTemplateColumns: overview ? 'minmax(0, 1fr)' : 'minmax(0, 1fr) minmax(360px, 28%)' },
    }}>
      <Paper variant="outlined" sx={{ p: 1, minWidth: 0, overflow: 'hidden' }}>
        {mobile ? <Stack spacing={1} aria-label="Assessment hierarchy for small screens">
          {projection.families.map(family => <details key={family.assessmentFrameworkNodeId}
            open={presentation.focusedFamilyAssessmentNodeId === family.assessmentFrameworkNodeId}>
            <summary style={{ padding: 12, cursor: 'pointer', opacity: matches.familyIds.has(family.assessmentFrameworkNodeId) ? 1 : .4 }}>
              {family.code} {family.title} ({family.controlCount} Controls)
            </summary>
            <Stack spacing={1} sx={{ pl: 1 }}>
              {projection.controls.filter(control => control.familyAssessmentNodeId === family.assessmentFrameworkNodeId)
                .map(control => <Box key={control.assessmentFrameworkNodeId}>
                  <Button fullWidth sx={{ justifyContent: 'flex-start', minHeight: 44, textAlign: 'left' }}
                    onClick={() => onSelectControl(control.assessmentFrameworkNodeId)}>
                    {control.code} {control.title}
                  </Button>
                  <Typography variant="body2" sx={{ px: 1 }}>{requirementStatusLabel(control.status)}</Typography>
                  <Button onClick={() => onNavigate(control.assessmentFrameworkNodeId)}>Go to Objectives</Button>
                </Box>)}
            </Stack>
          </details>)}
        </Stack> : <OrbitalCanvas projection={projection} level={presentation.level}
          familyId={familyId} controlId={controlId}
          mode={presentation.displayMode} zoom={presentation.zoomPercent} matches={matches} fitToView={fitToView}
          evidenceAvailable={evidenceAvailable} onFocusFamily={onFocusFamily}
          onPreviewControl={onPreviewControl} onSelectControl={onSelectControl} onNavigate={onNavigate} />}
      </Paper>
      {!overview ? <Paper component="aside" variant="outlined" aria-label="Control and Objective preview"
        sx={{ p: 2, minWidth: 0, position: 'sticky', top: 0, maxHeight: 'clamp(460px,61vh,850px)', overflowY: 'auto' }}>
        {preview ? <AssessmentControlMapPreview key={preview.assessmentFrameworkNodeId}
          projection={projection} controlId={preview.assessmentFrameworkNodeId}
          pinned={presentation.focusedControlAssessmentNodeId === preview.assessmentFrameworkNodeId}
          evidenceAvailable={evidenceAvailable} onNavigate={onNavigate} onFocusControl={onFocusControl} />
          : <Alert severity="info">Hover a Control to preview it. Click to select it and keep its full requirement text and Objectives here.</Alert>}
      </Paper> : null}
    </Box>
    <Box component="section" aria-label="Control Map legend" sx={{ mt: 2 }}>
      {presentation.displayMode !== 'evidence' ? <Stack direction="row" useFlexGap spacing={1} sx={{ flexWrap: 'wrap' }}>
        {statusKeys.map(status => <Chip key={status} color={statusColor(status)} variant="outlined" label={requirementStatusLabel(status)} />)}
      </Stack> : null}
      {presentation.displayMode !== 'trending' && evidenceAvailable ? <Box sx={{ mt: 1 }}>
        <Typography variant="body2" sx={{ fontWeight: 700 }}>
          {presentation.displayMode === 'both' ? 'Color: Assessment status. Pattern: outstanding Evidence Request status.' : 'Pattern: outstanding Evidence Request status.'}
        </Typography>
        <Stack direction="row" useFlexGap spacing={1.5} sx={{ flexWrap: 'wrap', mt: 1 }}>
          {evidencePatterns.map(pattern => <Stack direction="row" spacing={.75} key={pattern.key} sx={{ alignItems: 'center' }}>
            <svg width="26" height="26" aria-hidden="true">
              <defs stroke="currentColor"><PatternDefinition id={`${legendPrefix}-${pattern.key}`} value={pattern} /></defs>
              <rect width="26" height="26" fill={`url(#${legendPrefix}-${pattern.key})`} />
            </svg>
            <Typography variant="body2">{pattern.label}</Typography>
          </Stack>)}
          <Typography variant="body2">No pattern: no outstanding request linked to this Control.</Typography>
        </Stack>
      </Box> : null}
      <Typography variant="body2" color="text.secondary" sx={{ mt: 1 }}>
        Solid ring: selected Control. Dashed ring: current Assessment location. All Domains returns to the Framework. Fit applies only to the visible level. Drag the background to pan when needed.
      </Typography>
    </Box>
  </Box>
}
