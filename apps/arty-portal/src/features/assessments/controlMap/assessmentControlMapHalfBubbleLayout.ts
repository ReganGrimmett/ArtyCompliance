import type { AssessmentControlMapProjection } from './assessmentControlMapModel'
import type { OrbitalLayout, OrbitalLayoutFocus, OrbitalNode, OrbitalNodeKind } from './assessmentControlMapOrbitalLayout'
import { compareHalfBubbleControlCodes } from './assessmentControlMapHalfBubbleViewport'
import { packUniformHalfBubbleSeats as seats, compareHalfBubbleRingSeats } from './assessmentControlMapHalfBubbleUniform'

export type HalfBubbleArc = {
  familyId: string
  code: string
  title: string
  radius: number
  startAngle: number
  endAngle: number
  lineStartAngle: number
  lineEndAngle: number
  labelX: number
  labelY: number
  contextual: boolean
}
export type HalfBubbleLayout = OrbitalLayout & {
  arcs: HalfBubbleArc[]
  center: { x: number; y: number }
  focusPoint: { x: number; y: number }
}
export type HalfBubbleFocus = OrbitalLayoutFocus & { familyIds?: readonly string[] }

function ordered<T extends { sortOrder: number; code: string; assessmentFrameworkNodeId: string }>(items: readonly T[]) {
  return [...items].sort((a, b) => a.sortOrder - b.sortOrder ||
    a.code.localeCompare(b.code, 'en', { numeric: true }) ||
    a.assessmentFrameworkNodeId.localeCompare(b.assessmentFrameworkNodeId, 'en'))
}

/** A single Domain is a true drilldown. All canonical totals and identities stay in the projection. */
export function buildAssessmentControlMapHalfBubbleLayout(
  projection: AssessmentControlMapProjection,
  focus: HalfBubbleFocus,
): HalfBubbleLayout {
  const allFamilies = ordered(projection.families)
  const knownFamilies = new Set(allFamilies.map(item => item.assessmentFrameworkNodeId))
  if (projection.controls.some(item => !knownFamilies.has(item.familyAssessmentNodeId)))
    throw new Error('Control does not belong to an authorized Assessment Domain.')
  const filters = new Set(focus.familyIds ?? [])
  const families = allFamilies.filter(item => filters.size === 0 || filters.has(item.assessmentFrameworkNodeId))
  const family = focus.level === 'families' ? undefined : families.find(item => item.assessmentFrameworkNodeId === focus.familyId)
  const selectedFamilies = focus.level !== 'families' && focus.familyId ? family ? [family] : [] : families
  const controls = selectedFamilies.flatMap(group => projection.controls.filter(item =>
    item.familyAssessmentNodeId === group.assessmentFrameworkNodeId).sort(compareHalfBubbleControlCodes))
  const control = focus.level === 'objectives' ? controls.find(item => item.assessmentFrameworkNodeId === focus.controlId) : undefined
  const nodes: OrbitalNode[] = []
  const arcs: HalfBubbleArc[] = []
  const centerRadius = 96
  let outer = 200
  function add(kind: OrbitalNodeKind, id: string | null, familyId: string | null, x: number, y: number, radius: number) {
    nodes.push({ key: `${kind}:${id ?? projection.scope.frameworkVersionId}`, kind,
      assessmentNodeId: id, familyId, x, y, radius, contextual: false })
  }
  function packControls() {
    if (!controls.length) return
    const radius = 40
    const packed = seats(controls.length, radius, centerRadius + radius + 20)
    outer = packed.outer
    let cursor = 0
    const boundaries: { family: (typeof families)[number]; start: number; end: number; middle: number }[] = []
    for (const group of selectedFamilies) {
      const members = controls.filter(item => item.familyAssessmentNodeId === group.assessmentFrameworkNodeId)
      if (!members.length) continue
      const first = cursor
      const last = cursor + members.length - 1
      const reserved = packed.points.slice(first, last + 1).sort(compareHalfBubbleRingSeats)
      members.forEach((item, index) => {
        const point = reserved[index]!
        add('control', item.assessmentFrameworkNodeId, item.familyAssessmentNodeId, point.x, point.y, radius)
      })
      const start = first === 0 ? Math.PI : (packed.points[first]!.angle + packed.points[first - 1]!.angle) / 2
      const end = last === controls.length - 1 ? 0 : (packed.points[last]!.angle + packed.points[last + 1]!.angle) / 2
      boundaries.push({ family: group, start, end, middle: (start + end) / 2 })
      cursor += members.length
    }
    // Separate the outside brackets from every bubble, including their radius and halo.
    const arcRadius = outer + radius + 24
    const labelWidth = Math.max(40, ...boundaries.map(item => Array.from(item.family.code).length * 17 + 20))
    const labelRadius = Math.max(arcRadius + 42, boundaries.length * (labelWidth + 12) / (Math.PI - .18))
    const gap = (labelWidth + 12) / labelRadius
    const orderedLabels = [...boundaries].reverse()
    const angles = orderedLabels.map(item => item.middle)
    for (let index = 0; index < angles.length; index++) angles[index] = Math.max(angles[index]!, index ? angles[index - 1]! + gap : .09)
    if (angles.length && angles[angles.length - 1]! > Math.PI - .09) {
      angles[angles.length - 1] = Math.PI - .09
      for (let index = angles.length - 2; index >= 0; index--) angles[index] = Math.min(angles[index]!, angles[index + 1]! - gap)
    }
    const labelAngles = new Map(orderedLabels.map((item, index) => [item.family.assessmentFrameworkNodeId, angles[index]!]))
    for (const boundary of boundaries) {
      const inset = Math.min(10 / arcRadius, Math.max(0, boundary.start - boundary.end) / 5)
      const angle = labelAngles.get(boundary.family.assessmentFrameworkNodeId)!
      arcs.push({ familyId: boundary.family.assessmentFrameworkNodeId, code: boundary.family.code,
        title: boundary.family.title, radius: arcRadius, startAngle: boundary.start, endAngle: boundary.end,
        lineStartAngle: boundary.start - inset, lineEndAngle: boundary.end + inset,
        labelX: Math.cos(angle) * labelRadius, labelY: -Math.sin(angle) * labelRadius, contextual: false })
    }
  }
  if (focus.level === 'objectives') {
    if (control) {
      add('control', control.assessmentFrameworkNodeId, control.familyAssessmentNodeId, 0, 0, centerRadius)
      const objectives = ordered(projection.objectives.filter(item => item.controlAssessmentNodeId === control.assessmentFrameworkNodeId &&
        item.familyAssessmentNodeId === control.familyAssessmentNodeId))
      const packed = seats(objectives.length, 40, centerRadius + 60)
      outer = packed.outer
      const points = [...packed.points].sort(compareHalfBubbleRingSeats)
      objectives.forEach((item, index) => {
        const point = points[index]!
        add('objective', item.assessmentFrameworkNodeId, item.familyAssessmentNodeId, point.x, point.y, 40)
      })
    } else add('framework', null, null, 0, 0, centerRadius)
  } else if (focus.level === 'families') {
    add('framework', null, null, 0, 0, centerRadius)
    const packed = seats(families.length, 84, centerRadius + 104)
    outer = packed.outer
    const points = [...packed.points].sort(compareHalfBubbleRingSeats)
    families.forEach((item, index) => {
      const point = points[index]!
      add('family', item.assessmentFrameworkNodeId, item.assessmentFrameworkNodeId, point.x, point.y, 84)
    })
  } else {
    if (family) add('family', family.assessmentFrameworkNodeId, family.assessmentFrameworkNodeId, 0, 0, centerRadius)
    else add('framework', null, null, 0, 0, centerRadius)
    packControls()
  }
  // Actual labels and outside arcs contribute to bounds; there is no hidden context ring.
  const halfWidth = Math.max(outer + 110, ...nodes.map(item => Math.abs(item.x) + item.radius + 24),
    ...arcs.map(item => Math.abs(item.labelX) + item.code.length * 9 + 24))
  const baseline = Math.max(outer + 110, ...nodes.map(item => -item.y + item.radius + 24),
    ...arcs.map(item => -item.labelY + 36))
  const height = baseline + centerRadius + 24
  return {
    width: halfWidth * 2, height, links: [], center: { x: halfWidth, y: baseline },
    focusPoint: { x: halfWidth, y: height / 2 },
    nodes: nodes.map(item => ({ ...item, x: item.x + halfWidth, y: item.y + baseline })),
    arcs: arcs.map(item => ({ ...item, labelX: item.labelX + halfWidth, labelY: item.labelY + baseline })),
  }
}
