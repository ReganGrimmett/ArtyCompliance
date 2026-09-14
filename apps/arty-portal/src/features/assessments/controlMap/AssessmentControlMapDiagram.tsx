import { memo, useCallback, useId, useLayoutEffect, useMemo, useRef, useState } from 'react'
import {
  Alert, Box, Button, Chip, MenuItem, Paper, Popover, Stack, TextField, Typography, useMediaQuery, useTheme,
} from '@mui/material'
import type { AssessmentControlMapProjection, AssessmentControlMapStatus } from './assessmentControlMapModel'
import type { AssessmentControlMapPresentationState } from './assessmentControlMapState'
import { assessmentControlMapAspect, assessmentControlMapViewport, buildAssessmentControlMapOrbitalLayout, type OrbitalNode } from './assessmentControlMapOrbitalLayout'
import {
  assessmentControlMapEvidencePattern, assessmentControlMapStatusTone, queryAssessmentControlMap,
} from './assessmentControlMapQuery'
import AssessmentControlMapPreview from './AssessmentControlMapPreview'
import AssessmentControlMapSwimlane from './AssessmentControlMapSwimlane'
import type { SwimlaneEvidenceRecord } from './assessmentControlMapSwimlaneModel'
import { halfBubbleDetailScope, layoutHalfBubbleLabel, type HalfBubbleLabelLayout } from './assessmentControlMapHalfBubbleDetail'
import { layoutHalfBubbleControlLabel } from './assessmentControlMapHalfBubbleUniform'
import { halfBubbleFittedViewport } from './assessmentControlMapHalfBubbleViewport'
import { buildAssessmentControlMapHalfBubbleLayout } from './assessmentControlMapHalfBubbleLayout'
import {
  assessmentControlMapDomainColors, controlMapCameraKey, controlMapRevealDelta, measuredControlMapViewport,
  type ControlMapCanvasLayout, type ControlMapColorEncoding,
} from './assessmentControlMapVisualStability'
import { requirementStatusLabel } from '../requirements/models/assessmentRequirementsExperienceModel'

export type AssessmentControlMapDiagramProps = {
  projection: AssessmentControlMapProjection
  presentation: AssessmentControlMapPresentationState
  evidenceAvailable: boolean
  evidenceRequests?: readonly SwimlaneEvidenceRecord[] | null
  fitToView?: boolean
  nowUtc: number
  onFocusFamily: (id: string | null) => void
  onFocusControl: (id: string) => void
  onPreviewControl: (id: string) => void
  onNavigate: (id: string) => void
  onSelectControl?: (id: string) => void
  onLevelChange?: (level: AssessmentControlMapPresentationState['level']) => void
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

type CanvasProps = Omit<AssessmentControlMapDiagramProps, 'presentation' | 'onFocusControl' | 'onLevelChange' | 'nowUtc'> & {
  visualization: 'orbital' | 'half-bubble'
  colorEncoding: ControlMapColorEncoding
  level: AssessmentControlMapPresentationState['level']
  familyId: string | null
  familyIds: readonly string[]
  controlId: string | null
  mode: AssessmentControlMapPresentationState['displayMode']
  zoom: number
  matches: ReturnType<typeof queryAssessmentControlMap>
}
const ControlMapCanvas = memo(function ControlMapCanvas({
  projection, level, familyId, familyIds, controlId, mode, zoom, matches, evidenceAvailable, fitToView = false, visualization, colorEncoding,
  onFocusFamily, onPreviewControl, onNavigate, onSelectControl = onPreviewControl,
}: CanvasProps) {
  const theme = useTheme()
  const halfBubble = visualization === 'half-bubble'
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
    let frame: number | null = null
    const measure = () => {
      frame = null
      setSize(current => measuredControlMapViewport(current, element.clientWidth, element.clientHeight))
    }
    const observer = new ResizeObserver(() => {
      if (frame === null) frame = requestAnimationFrame(measure)
    })
    observer.observe(element)
    frame = requestAnimationFrame(measure)
    return () => { observer.disconnect(); if (frame !== null) cancelAnimationFrame(frame) }
  }, [])
  const layoutControlId = level === 'objectives' ? controlId : null
  const aspect = assessmentControlMapAspect(size)
  // Both paths expose an explicitly typed render contract. Do not infer subtype
  // members with `in` checks against a structurally assignable base layout.
  const layout = useMemo<ControlMapCanvasLayout>(() => {
    if (halfBubble) return buildAssessmentControlMapHalfBubbleLayout(
      projection, { level, familyId, familyIds, controlId: layoutControlId },
    )
    const orbital = buildAssessmentControlMapOrbitalLayout(
      projection, { level, familyId, controlId: layoutControlId }, aspect,
    )
    const center = { x: orbital.width / 2, y: orbital.height / 2 }
    return { ...orbital, arcs: [], center, focusPoint: center }
  }, [projection, level, familyId, familyIds, layoutControlId, aspect, halfBubble])
  const dimensions = halfBubble
    ? halfBubbleFittedViewport(layout, size, zoom, fitToView)
    : assessmentControlMapViewport(layout, size, zoom, fitToView)
  const scale = dimensions.scale
  const cameraKey = useMemo(() => controlMapCameraKey(layout), [layout])
  const focalX = layout.focusPoint.x
  const focalY = layout.focusPoint.y
  const domainColors = useMemo(() => assessmentControlMapDomainColors(projection.families), [projection.families])

  useLayoutEffect(() => {
    const element = viewport.current
    if (!element) return
    // Identical geometry from a status/evidence refresh must not recenter a panned map.
    element.scrollTo({
      left: fitToView ? 0 : Math.max(0, focalX * scale - element.clientWidth / 2),
      top: fitToView ? 0 : Math.max(0, focalY * scale - element.clientHeight / 2),
      behavior: 'auto',
    })
  }, [cameraKey, visualization, level, familyId, layoutControlId, focalX, focalY, scale, fitToView, size.width, size.height])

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
    halfBubble ? 26 : item.kind === 'framework' ? 32 : item.kind === 'family' ? 26 : 24
  const [fontRevision, setFontRevision] = useState(0)
  useLayoutEffect(() => {
    let active = true
    const refresh = () => { if (active) setFontRevision(value => value + 1) }
    document.fonts.addEventListener('loadingdone', refresh)
    void document.fonts.ready.then(refresh)
    return () => { active = false; document.fonts.removeEventListener('loadingdone', refresh) }
  }, [])
  // Compute every label before publishing the memo result. Consumers only read
  // the snapshot; no returned closure mutates a cache from a prior render.
  const halfBubbleLabels = useMemo<ReadonlyMap<string, HalfBubbleLabelLayout>>(() => {
    const labels = new Map<string, HalfBubbleLabelLayout>()
    if (!halfBubble) return labels
    const context = typeof document === 'undefined' ? null : document.createElement('canvas').getContext('2d')
    const familyById = new Map(projection.families.map(item => [item.assessmentFrameworkNodeId, item]))
    const controlById = new Map(projection.controls.map(item => [item.assessmentFrameworkNodeId, item]))
    const objectiveById = new Map(projection.objectives.map(item => [item.assessmentFrameworkNodeId, item]))
    const measure = context ? (text: string, size: number) => {
      context.font = `650 ${size}px ${theme.typography.fontFamily}`
      const metrics = context.measureText(text)
      return Math.max(metrics.width, Math.abs(metrics.actualBoundingBoxLeft) + Math.abs(metrics.actualBoundingBoxRight))
    } : undefined
    for (const node of layout.nodes) {
      const id = node.assessmentNodeId ?? ''
      const family = familyById.get(id)
      const lines = node.kind === 'framework'
        ? [projection.scope.frameworkName, `${projection.metrics.controlCount} Controls`]
        : node.kind === 'family'
          ? [family?.code ?? '', family?.title ?? '', `${family?.controlCount ?? 0} Controls`]
          : [controlById.get(id)?.shortCode ?? objectiveById.get(id)?.shortCode ?? '']
      const label = node.kind === 'control'
        ? layoutHalfBubbleControlLabel(lines[0] ?? '', node.radius, 26, measure)
        : layoutHalfBubbleLabel(lines, node.radius, 26, measure)
      labels.set(`${fontRevision}:${node.key}`, label)
    }
    return labels
  }, [halfBubble, layout.nodes, projection.families, projection.controls, projection.objectives,
    projection.scope.frameworkName, projection.metrics.controlCount, theme.typography.fontFamily, fontRevision])
  function fittedLabel(node: OrbitalNode) {
    const label = halfBubbleLabels.get(`${fontRevision}:${node.key}`)
    if (!label) throw new Error(`Missing fitted Control Map label: ${node.key}`)
    return label
  }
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
    const domainColor = domainColors.get(node.familyId ?? id ?? '') ?? theme.palette.grey[600]
    const statusFill = tone === 'neutral' ? theme.palette.grey[600] : theme.palette[tone].main
    const domainEncoded = halfBubble && colorEncoding === 'domain' && node.kind !== 'framework'
    const fill = node.kind === 'framework' ? theme.palette.primary.main :
      node.contextual ? theme.palette.grey[600] :
      domainEncoded ? domainColor : palette?.main ?? theme.palette.grey[600]
    const current = projection.currentLocation
    const currentLocation = Boolean(id && [
      current?.familyAssessmentNodeId, current?.controlAssessmentNodeId, current?.objectiveAssessmentNodeId,
    ].includes(id))
    const selected = node.kind === 'control' && id === controlId
    const label = node.kind === 'framework' ? projection.scope.frameworkName
      : `${node.kind} ${item?.code ?? ''}, ${item?.title ?? ''}, ${requirementStatusLabel(item?.status ?? 'not-started')}${
        showEvidence && statuses.length ? `, Evidence Requests: ${statuses.join(', ')}` : ''}`
    const lines = node.kind === 'framework'
      ? halfBubble ? [projection.scope.frameworkName, `${projection.metrics.controlCount} Controls`]
        : [...wrap(projection.scope.frameworkName, 20), projection.scope.frameworkRevision, `${projection.metrics.objectiveCount} Objectives`]
      : node.kind === 'family'
        ? halfBubble ? [family?.code ?? '', family?.title ?? '', `${family?.controlCount ?? 0} Controls`]
          : [family?.code ?? '', ...wrap(family?.title ?? '', 19), `${family?.controlCount ?? 0} Controls`]
        : [control?.shortCode ?? objective?.shortCode ?? '']
    return { fill, domainColor, domainEncoded, statusFill, selected, currentLocation, label, lines, pattern, matched }
  }
  function emphasis(node: OrbitalNode) {
    const normal = node.kind === 'framework' ? 1.12 : node.kind === 'family' ? 1.28 : 1.65
    const contextual = node.contextual && !halfBubble ? 3.125 : 1
    // Even Fit overview has a readable, magnified hover/focus target.
    return Math.max(normal * contextual, 18 / Math.max(.001, (halfBubble ? fittedLabel(node).fontSize : fontSize(node)) * scale * (node.contextual && !halfBubble ? .32 : 1)))
  }
  function graphics(node: OrbitalNode, enlarged = false) {
    const value = details(node)
    const contextualScale = node.contextual && !halfBubble ? .32 : 1
    const halfLabel = halfBubble ? fittedLabel(node) : null
    const textSize = halfLabel?.fontSize ?? fontSize(node) * contextualScale
    const rows = halfLabel?.lines ?? (!enlarged && node.contextual && !halfBubble
      ? node.kind === 'family' ? [families.get(node.assessmentNodeId ?? '')?.code ?? ''] : []
      : value.lines)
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
      {value.domainEncoded && mode !== 'evidence' ? <circle data-status-dot="true"
        cx={node.radius * .66} cy={node.radius * .64} r={node.radius * .18}
        fill={node.contextual ? theme.palette.grey[600] : value.statusFill}
        stroke={theme.palette.background.paper} strokeWidth="2" vectorEffect="non-scaling-stroke" /> : null}
      <text data-bubble-label="true" data-label-policy={halfBubble && node.kind === 'control' ? 'single-line' : 'wrapped'} textAnchor="middle" fill={theme.palette.getContrastText(value.fill)} pointerEvents="none"
        fontFamily={theme.typography.fontFamily} fontWeight="650" fontSize={textSize}>
        {rows.map((line, index) => <tspan key={`${index}:${line}`} x="0"
          y={(index - (rows.length - 1) / 2) * (halfLabel?.lineHeight ?? textSize * 1.16) + textSize * .34}>{line}</tspan>)}
      </text>
    </>
  }
  const activeNode = activeKey ? byKey.get(activeKey) : undefined
  // Keep an enlarged edge Control inside its outside bracket without moving the
  // actual node or its stable pointer target. This is a view-only magnifier offset.
  const lensPosition = (() => {
    if (!activeNode) return { x: 0, y: 0 }
    const arc = halfBubble && activeNode.kind === 'control'
      ? layout.arcs.find(item => item.familyId === activeNode.familyId) : undefined
    if (!arc) return activeNode
    const x = activeNode.x - layout.center.x
    const y = activeNode.y - layout.center.y
    const distance = Math.hypot(x, y)
    const allowed = Math.max(0, arc.radius - (activeNode.radius + 12) * emphasis(activeNode) - 8)
    const ratio = distance > 0 ? Math.min(1, allowed / distance) : 1
    return { x: layout.center.x + x * ratio, y: layout.center.y + y * ratio }
  })()

  return <Box ref={viewport} data-testid={`assessment-control-map-${visualization}-canvas`}
    data-view-mode={halfBubble || fitToView ? 'fit' : 'readable'} data-render-scale={scale}
    data-color-encoding={colorEncoding}
    data-viewport-width={size.width} data-viewport-height={size.height}
    role="region" tabIndex={0} aria-label="Control Map canvas. Drag the background to pan or use the scrollbars."
    onPointerDown={event => {
      if (event.button !== 0 || event.pointerType !== 'mouse' ||
          (event.target instanceof Element && event.target.closest('[data-node-id], [data-domain-arc]'))) return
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
    sx={{ overflow: 'scroll', scrollbarGutter: 'stable', overflowAnchor: 'none', scrollBehavior: 'auto',
      height: 'clamp(460px,61vh,850px)', borderRadius: 2,
      ...(halfBubble ? { height: '100%', minHeight: 0, overflow: 'auto' } : {}),
      cursor: dragging ? 'grabbing' : 'grab', overscrollBehavior: 'contain',
      '&:focus-visible': { outline: '2px solid', outlineColor: 'primary.main', outlineOffset: -2 },
      '& [data-domain-label-target]:focus-visible': {
        outline: 'none', '& [data-domain-label-hit]': { stroke: theme.palette.primary.main, strokeWidth: 2 },
      } }}>
    <svg role="group" aria-label={halfBubble ? 'Half Bubble Assessment hierarchy' : 'Orbital Assessment hierarchy'}
      viewBox={`0 0 ${layout.width} ${layout.height}`}
      width={dimensions.width} height={dimensions.height}
      style={{ display: 'block', width: Math.floor(dimensions.width), height: Math.floor(dimensions.height),
        maxWidth: 'none', marginInline: 'auto', marginBlock: Math.max(0, Math.floor((size.height - dimensions.height) / 2)), userSelect: dragging ? 'none' : undefined }}>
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
      {layout.arcs.map(arc => {
        const point = (angle: number) => ({
          x: layout.center.x + Math.cos(angle) * arc.radius,
          y: layout.center.y - Math.sin(angle) * arc.radius,
        })
        const start = point(arc.lineStartAngle)
        const end = point(arc.lineEndAngle)
        const select = () => onFocusFamily(arc.familyId === familyId ? null : arc.familyId)
        // The keyboard/click target is the label, not the bounding box of an
        // entire curved segment, whose center can be empty SVG background.
        const labelWidth = Math.max(40, Array.from(arc.code).length * 17 + 20)
        return <g key={`${arc.familyId}:${arc.contextual}`} data-domain-arc={arc.familyId}
          onClick={select}
          style={{ cursor: 'pointer', opacity: arc.contextual ? .5 : 1 }}>
          <path data-domain-swatch={arc.familyId} d={`M${start.x} ${start.y} A${arc.radius} ${arc.radius} 0 0 1 ${end.x} ${end.y}`}
            fill="none" stroke={arc.contextual ? theme.palette.grey[500] : domainColors.get(arc.familyId)}
            strokeWidth="2" strokeLinecap="round" vectorEffect="non-scaling-stroke" pointerEvents="stroke" />
          <g data-domain-label-target={arc.familyId}
            role="button" tabIndex={0} aria-label={`Focus Domain ${arc.code} ${arc.title}`}
            aria-pressed={familyId === arc.familyId}
            onKeyDown={event => {
              if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); select() }
            }}
            style={{ outline: 'none' }}>
            <title>{`${arc.code} ${arc.title}`}</title>
            <rect data-domain-label-hit="true"
              x={arc.labelX - labelWidth / 2} y={arc.labelY - 28}
              width={labelWidth} height="38" rx="6"
              fill="transparent" pointerEvents="all" vectorEffect="non-scaling-stroke" aria-hidden="true" />
            <text data-domain-label="true" x={arc.labelX} y={arc.labelY} fontFamily={theme.typography.fontFamily}
              fill={arc.contextual ? theme.palette.text.secondary : domainColors.get(arc.familyId)}
              fontWeight="700" textAnchor="middle" fontSize="24" pointerEvents="none">
              {arc.code}
            </text>
          </g>
        </g>
      })}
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
            if (event.currentTarget.matches(':focus-visible') && viewport.current) {
              const host = viewport.current
              const delta = controlMapRevealDelta(host.getBoundingClientRect(), event.currentTarget.getBoundingClientRect())
              if (delta.x || delta.y) host.scrollBy({ left: delta.x, top: delta.y, behavior: 'auto' })
            }
            if (node.kind === 'control' && id) onPreviewControl(id)
          }}
          onBlur={() => setFocused(current => current === node.key ? null : current)}
          onKeyDown={event => {
            if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); activate() }
          }}
          style={{ cursor: 'pointer', outline: 'none',
            opacity: value.matched ? node.contextual ? .4 : 1 : .22,
            transform: `translate(${node.x}px, ${node.y}px)`,
            transition: reducedMotion ? 'none' : 'opacity 120ms ease' }}>
          <title>{value.label}</title>
          <g pointerEvents="none">{graphics(node)}</g>
          <circle data-node-hit-target="true" r={node.radius}
            fill="transparent" pointerEvents="all" aria-hidden="true" />
        </g>
      })}
      {activeNode ? <g aria-hidden="true" pointerEvents="none" data-testid="control-map-hover-lens"
        data-hover-node-id={activeNode.assessmentNodeId ?? 'framework'}
        transform={`translate(${lensPosition.x} ${lensPosition.y})`}>
        <g style={{ transform: `scale(${emphasis(activeNode)})`,
          transition: reducedMotion ? 'none' : 'transform 160ms ease' }}>
          {graphics(activeNode, true)}
        </g>
      </g> : null}
    </svg>
  </Box>
})

export default function AssessmentControlMapDiagram({
  projection, presentation, evidenceAvailable, evidenceRequests = null, nowUtc, fitToView = false,
  onFocusFamily, onFocusControl, onPreviewControl, onNavigate, onSelectControl = onPreviewControl, onLevelChange,
}: AssessmentControlMapDiagramProps) {
  const halfBubble = presentation.visualization === 'half-bubble'
  const swimlane = presentation.visualization === 'swimlane'
  const visualization = presentation.visualization
  const mobile = useMediaQuery('(max-width:599px)')
  const narrowPreview = useMediaQuery('(max-width:1099px)')
  const fittedWorkspace = (halfBubble || swimlane) && !mobile
  const [domainKeyAnchor, setDomainKeyAnchor] = useState<HTMLElement | null>(null)
  const [legendAnchor, setLegendAnchor] = useState<HTMLElement | null>(null)
  const selectControl = useCallback((id: string) => {
    onSelectControl(id)
  }, [onSelectControl])
  const previewControl = useCallback((id: string) => {
    onPreviewControl(id)
  }, [onPreviewControl])
  const [halfBubbleEncoding, setHalfBubbleEncoding] = useState<ControlMapColorEncoding>('domain')
  const colorEncoding = halfBubble ? halfBubbleEncoding : 'status'
  const domainColors = useMemo(() => assessmentControlMapDomainColors(projection.families), [projection.families])
  const matches = useMemo(() => queryAssessmentControlMap(
    projection, presentation.search, presentation.filters, nowUtc,
  ), [projection, presentation.search, presentation.filters, nowUtc])
  const controlId = presentation.focusedControlAssessmentNodeId ??
    projection.currentLocation?.controlAssessmentNodeId ?? null
  const detailScope = halfBubbleDetailScope(projection, presentation, narrowPreview && !mobile)
  const familyId = halfBubble ? detailScope.familyId
    : presentation.level === 'families' ? null : presentation.focusedFamilyAssessmentNodeId
  const familyIds = useMemo(() => presentation.filters.familyAssessmentNodeIds, [presentation.filters.familyAssessmentNodeIds])
  const selectedFamily = projection.families.find(item => item.assessmentFrameworkNodeId === familyId)
  const overview = presentation.level === 'families' ||
    (!halfBubble && !swimlane && !selectedFamily && !(presentation.level === 'objectives' && controlId))
  const previewId = presentation.focusedControlAssessmentNodeId ?? presentation.hoveredControlAssessmentNodeId ?? controlId
  const preview = !overview ? projection.controls.find(item => item.assessmentFrameworkNodeId === previewId &&
    (!selectedFamily || item.familyAssessmentNodeId === selectedFamily.assessmentFrameworkNodeId) &&
    (!halfBubble || familyIds.length === 0 || familyIds.includes(item.familyAssessmentNodeId))) : undefined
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

  const legend = (
<Box component="section" aria-label="Control Map legend" sx={{ mt: 2 }}>
      {halfBubble ? <Typography variant="body2" sx={{ fontWeight: 700, mb: 1 }} data-testid="half-bubble-color-legend">
        {colorEncoding === 'domain'
          ? presentation.displayMode === 'evidence' ? 'Fill: Domain. Pattern: outstanding Evidence Request status.'
            : 'Fill: Domain. Small dot: Assessment status.'
          : presentation.displayMode === 'evidence' ? 'Neutral fill. Pattern: outstanding Evidence Request status.'
            : 'Fill: Assessment status. Colored arc and label: Domain.'}
        {' '}Domain colors identify grouping, not compliance status.
      </Typography> : null}
      {presentation.displayMode !== 'evidence' ? <Stack direction="row" useFlexGap spacing={1} sx={{ flexWrap: 'wrap' }}>
        {statusKeys.map(status => <Chip key={status} color={statusColor(status)} variant="outlined" label={requirementStatusLabel(status)} />)}
      </Stack> : null}
      {presentation.displayMode !== 'trending' && evidenceAvailable ? <Box sx={{ mt: 1 }}>
        <Typography variant="body2" sx={{ fontWeight: 700 }}>
          {presentation.displayMode === 'both'
            ? halfBubble && colorEncoding === 'domain'
              ? 'Domain fill and Assessment status dot. Pattern: outstanding Evidence Request status.'
              : 'Color: Assessment status. Pattern: outstanding Evidence Request status.'
            : 'Pattern: outstanding Evidence Request status.'}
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
        Solid ring: selected Control. Dashed ring: current Assessment location.
        {' '}{halfBubble
          ? 'All Controls restores the complete semicircle; Domain focus shows only the selected Domain.'
          : swimlane ? 'Family focus emphasizes one lane without hiding the other Families.' : 'All Domains returns to the Framework.'}
        {' '}{swimlane ? 'Rails scroll locally. Arrow keys move between Controls or Family rows.' : 'Fit applies only to the visible level. Drag the background to pan when needed.'}
      </Typography>
    </Box>
  )

  return <Box sx={{
    p: { xs: 1.5, md: 2 }, minWidth: 0, width: '100%', boxSizing: 'border-box',
    ...(fittedWorkspace ? { p: 1, minHeight: 0, height: '100%', display: 'flex', flexDirection: 'column', gap: .75 } : {}),
  }} data-testid={`assessment-control-map-${visualization}`}>
    <Typography variant="body2" color="text.secondary"
      sx={{ mb: fittedWorkspace ? 0 : 1.5, flexShrink: 0 }} role="status">
      {matches.objectiveIds.size} of {projection.metrics.objectiveCount} Objectives match.
      {' '}{fittedWorkspace ? 'Select a Control for its full requirement and Objectives.' : overview
        ? 'Select a Domain to explore its Controls.'
        : 'Hover or focus to enlarge. Click a Control to pin its Objectives here; the map stays open.'}
    </Typography>
    <Stack direction={{ xs: 'column', sm: 'row' }} useFlexGap spacing={1}
      data-testid="control-map-view-toolbar"
      sx={{ mb: fittedWorkspace ? 0 : 1.5, flexShrink: 0, flexWrap: 'wrap', alignItems: { sm: 'center' } }}>
      <Button onClick={() => halfBubble || swimlane ? onLevelChange?.('families') : onFocusFamily(null)}
        disabled={overview} sx={{ minHeight: 36 }}>
        {swimlane ? 'All Families' : 'All Domains'}
      </Button>
      {halfBubble || swimlane ? <Button onClick={() => onLevelChange?.('controls')}
        disabled={presentation.level === 'controls' && !familyId} sx={{ minHeight: 36 }}>
        All Controls
      </Button> : null}
      <TextField select size="small" label={swimlane ? "Focus Family" : "Map Domain"} value={selectedFamily?.assessmentFrameworkNodeId ?? ''}
        sx={{ minWidth: 200, flex: { xs: '1 1 auto', sm: fittedWorkspace ? '0 1 240px' : '0 1 360px' } }}
        onChange={event => onFocusFamily(event.target.value || null)}>
        <MenuItem value="">{halfBubble || swimlane ? 'All Controls' : 'All Domains'}</MenuItem>
        {projection.families.map(family => <MenuItem key={family.assessmentFrameworkNodeId}
          value={family.assessmentFrameworkNodeId}>{family.code} {family.title}</MenuItem>)}
      </TextField>
      {!halfBubble ? <Typography variant="body2" color="text.secondary" data-testid="control-map-visible-scope">
        {swimlane ? `${projection.metrics.familyCount} Family lanes in canonical order` : overview ? `${projection.metrics.familyCount} Domains` :
          presentation.level === 'objectives' ? 'Selected Control Objectives' :
          `${selectedFamily?.controlCount ?? 0} Controls in ${selectedFamily?.title ?? 'this Domain'}`}
      </Typography> : <>
        <Stack direction="row" useFlexGap spacing={.75} role="group" aria-label="Half Bubble color encoding">
          <Button aria-pressed={colorEncoding === 'domain'} variant={colorEncoding === 'domain' ? 'contained' : 'outlined'}
            onClick={() => setHalfBubbleEncoding('domain')}>Domain colors</Button>
          <Button aria-pressed={colorEncoding === 'status'} variant={colorEncoding === 'status' ? 'contained' : 'outlined'}
            onClick={() => setHalfBubbleEncoding('status')}>Assessment status colors</Button>
        </Stack>
        <Button aria-label="Half Bubble Domains key" aria-haspopup="dialog" aria-expanded={Boolean(domainKeyAnchor)}
          onClick={event => setDomainKeyAnchor(event.currentTarget)}>Domain key</Button>
        <Button aria-haspopup="dialog" aria-expanded={Boolean(legendAnchor)}
          onClick={event => setLegendAnchor(event.currentTarget)}>Legend</Button>
      </>}
      {swimlane ? <Button aria-haspopup="dialog" aria-expanded={Boolean(legendAnchor)}
        onClick={event => setLegendAnchor(event.currentTarget)}>Legend</Button> : null}
    </Stack>
    {halfBubble ? <Popover open={Boolean(domainKeyAnchor)} anchorEl={domainKeyAnchor}
      onClose={() => setDomainKeyAnchor(null)} anchorOrigin={{ vertical: 'bottom', horizontal: 'left' }}
      slotProps={{ paper: { role: 'dialog', 'aria-label': 'Half Bubble Domain key',
        sx: { p: 1.5, maxWidth: 'min(640px, 90vw)', maxHeight: '60dvh', overflowY: 'auto' } } }}>
      <Typography component="h3" sx={{ fontWeight: 700, mb: 1 }}>Domain colors</Typography>
      <Stack direction="row" useFlexGap spacing={1} role="group" aria-label="Half Bubble Domains"
        sx={{ flexWrap: 'wrap' }}>
        {projection.families.map(family => <Button key={family.assessmentFrameworkNodeId}
          variant={familyId === family.assessmentFrameworkNodeId ? 'contained' : 'outlined'}
          sx={{ minHeight: 40, textTransform: 'none' }}
          onClick={() => {
            setDomainKeyAnchor(null)
            onFocusFamily(familyId === family.assessmentFrameworkNodeId ? null : family.assessmentFrameworkNodeId)
          }}>
          <Box component="span" aria-hidden="true" data-domain-swatch={family.assessmentFrameworkNodeId}
            sx={{ width: 12, height: 12, borderRadius: '50%', mr: 1, flexShrink: 0,
              bgcolor: domainColors.get(family.assessmentFrameworkNodeId), border: '1px solid', borderColor: 'divider' }} />
          {family.code} {family.title}
        </Button>)}
      </Stack>
    </Popover> : null}
    {!swimlane && presentation.level === 'objectives' && !controlId ? <TextField select fullWidth
      label="Choose a Control for Sub Objectives" value="" sx={{ mb: 2 }}
      onChange={event => onFocusControl(event.target.value)}>
      {projection.controls.map(control => <MenuItem key={control.assessmentFrameworkNodeId}
        value={control.assessmentFrameworkNodeId}>{control.code} {control.title}</MenuItem>)}
    </TextField> : null}
    <Box data-testid="control-map-diagram-grid" data-preview-layout={fittedWorkspace ? 'docked' : 'stacked'} sx={{
      display: 'grid', gap: 2, minWidth: 0, alignItems: 'start', gridTemplateColumns: 'minmax(0, 1fr)',
      '@media (min-width:1200px)': { gridTemplateColumns: overview ? 'minmax(0, 1fr)' : 'minmax(0, 1fr) minmax(360px, 28%)' },
      ...(fittedWorkspace ? {
        flex: '1 1 0', minHeight: 0, position: 'relative', alignItems: 'stretch', gap: 1,
        gridTemplateRows: 'minmax(0, 1fr)',
        gridTemplateColumns: overview ? 'minmax(0, 1fr)' : 'minmax(0, 1fr) clamp(260px, 34%, 340px)',
        '@media (min-width:1200px)': { gridTemplateColumns: overview ? 'minmax(0, 1fr)' : 'minmax(0, 1fr) minmax(300px, 26%)' },
      } : {}),
    }}>
      <Paper variant="outlined" sx={{ p: 1, minWidth: 0, overflow: 'hidden',
        ...(fittedWorkspace ? { minHeight: 0, height: '100%', boxSizing: 'border-box' } : {}) }}>
        {swimlane ? <AssessmentControlMapSwimlane projection={projection} presentation={presentation}
          matches={matches} evidence={evidenceAvailable ? evidenceRequests : null}
          evidenceAvailable={evidenceAvailable} fitToView={fitToView}
          onFocusFamily={onFocusFamily} onPreviewControl={previewControl} onSelectControl={selectControl} onNavigate={onNavigate} />
          : mobile ? <Stack spacing={1} aria-label="Assessment hierarchy for small screens">
          {projection.families.map(family => <details key={family.assessmentFrameworkNodeId}
            open={presentation.focusedFamilyAssessmentNodeId === family.assessmentFrameworkNodeId}>
            <summary style={{ padding: 12, cursor: 'pointer', opacity: matches.familyIds.has(family.assessmentFrameworkNodeId) ? 1 : .4 }}>
              {family.code} {family.title} ({family.controlCount} Controls)
            </summary>
            <Stack spacing={1} sx={{ pl: 1 }}>
              {projection.controls.filter(control => control.familyAssessmentNodeId === family.assessmentFrameworkNodeId)
                .map(control => <Box key={control.assessmentFrameworkNodeId}>
                  <Button fullWidth sx={{ justifyContent: 'flex-start', minHeight: 44, textAlign: 'left' }}
                    onClick={() => selectControl(control.assessmentFrameworkNodeId)}>
                    {control.code} {control.title}
                  </Button>
                  <Typography variant="body2" sx={{ px: 1 }}>{requirementStatusLabel(control.status)}</Typography>
                  <Button onClick={() => onNavigate(control.assessmentFrameworkNodeId)}>Go to Objectives</Button>
                </Box>)}
            </Stack>
          </details>)}
        </Stack> : <ControlMapCanvas projection={projection} visualization={halfBubble ? 'half-bubble' : 'orbital'} colorEncoding={colorEncoding} level={presentation.level}
          familyId={familyId} familyIds={familyIds} controlId={controlId}
          mode={presentation.displayMode} zoom={presentation.zoomPercent} matches={matches} fitToView={fitToView}
          evidenceAvailable={evidenceAvailable} onFocusFamily={onFocusFamily}
          onPreviewControl={previewControl} onSelectControl={selectControl} onNavigate={onNavigate} />}
      </Paper>
      {!overview ? <Paper component="aside" variant="outlined" aria-label="Control and Objective preview"
        sx={{ p: 2, minWidth: 0, position: 'sticky', top: 0, height: 'clamp(460px,61vh,850px)',
          boxSizing: 'border-box', overflowY: 'auto', scrollbarGutter: 'stable', overflowAnchor: 'none',
          overscrollBehavior: 'contain',
          ...(fittedWorkspace ? { minHeight: 0, height: '100%', position: 'relative', p: 1.5 } : {}),
        }}>
        {preview ? <AssessmentControlMapPreview key={preview.assessmentFrameworkNodeId}
          projection={projection} controlId={preview.assessmentFrameworkNodeId}
          pinned={presentation.focusedControlAssessmentNodeId === preview.assessmentFrameworkNodeId}
          evidenceAvailable={evidenceAvailable} onNavigate={onNavigate} onFocusControl={onFocusControl} />
          : <Alert severity="info">Hover a Control to preview it. Click to select it and keep its full requirement text and Objectives here.</Alert>}
      </Paper> : null}
    </Box>

    {fittedWorkspace ? <Stack direction="row" useFlexGap spacing={1}
      sx={{ flexShrink: 0, alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap' }}>
      <Typography variant="body2" data-testid={swimlane ? "swimlane-color-legend" : "half-bubble-color-legend"}>
        {swimlane ? presentation.displayMode === 'evidence'
          ? 'Neutral fill. Pattern: outstanding Evidence Request status.'
          : presentation.displayMode === 'both'
            ? 'Color: Assessment status. Pattern: outstanding Evidence Request status.'
            : 'Color: canonical Assessment status.'
          : colorEncoding === 'domain'
          ? presentation.displayMode === 'evidence' ? 'Fill: Domain. Pattern: outstanding Evidence Request status.'
            : 'Fill: Domain. Small dot: Assessment status.'
          : 'Fill: Assessment status. Colored arc and label: Domain.'}
      </Typography>
      <Typography variant="body2" color="text.secondary" data-testid={swimlane ? "swimlane-sequence-hint" : "half-bubble-sequence-hint"}>
        {swimlane ? 'Each Family: canonical order from left to right.' : 'Each Domain: outer arc left to right, then inward.'}
      </Typography>
    </Stack> : legend}
    {halfBubble || swimlane ? <Popover open={Boolean(legendAnchor)} anchorEl={legendAnchor}
      onClose={() => setLegendAnchor(null)} anchorOrigin={{ vertical: 'bottom', horizontal: 'right' }}
      transformOrigin={{ vertical: 'top', horizontal: 'right' }}
      slotProps={{ paper: { role: 'dialog', 'aria-label': 'Control Map legend details',
        sx: { p: 2, width: 'min(540px, 90vw)', maxHeight: '60dvh', overflowY: 'auto' } } }}>
      {legend}
    </Popover> : null}

  </Box>
}
