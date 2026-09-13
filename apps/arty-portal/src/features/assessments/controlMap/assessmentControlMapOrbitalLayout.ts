import type { AssessmentControlMapProjection } from './assessmentControlMapModel'
import type { AssessmentControlMapLevel } from './assessmentControlMapState'

export type OrbitalNodeKind = 'framework' | 'family' | 'control' | 'objective'
export type OrbitalNode = {
  key: string
  kind: OrbitalNodeKind
  assessmentNodeId: string | null
  familyId: string | null
  x: number
  y: number
  radius: number
  contextual: boolean
}
export type OrbitalLayout = {
  width: number
  height: number
  nodes: OrbitalNode[]
  links: { from: string; to: string }[]
}
export type OrbitalLayoutFocus = {
  level: AssessmentControlMapLevel
  familyId: string | null
  controlId: string | null
}

/** At default readable zoom, labels must not be silently reduced to a few pixels. */
export const orbitalReadableScaleFloor = .55
export function assessmentControlMapViewport(
  layout: Pick<OrbitalLayout, 'width' | 'height'>,
  viewport: { width: number; height: number },
  zoom: number,
  fitOverview: boolean,
) {
  const width = Math.max(1, Number.isFinite(viewport.width) ? viewport.width : 960)
  const height = Math.max(1, Number.isFinite(viewport.height) ? viewport.height : 560)
  const fit = Math.min(width / layout.width, height / layout.height)
  const percent = Number.isFinite(zoom) ? Math.min(160, Math.max(60, zoom)) : 100
  const scale = fitOverview
    ? fit
    : Math.max(orbitalReadableScaleFloor, Math.min(1, fit)) * percent / 100
  return { scale, width: layout.width * scale, height: layout.height * scale }
}

/** Account for fixed bubble/padding extents before choosing the orbital aspect ratio. */
export function assessmentControlMapAspect(viewport: { width: number; height: number }) {
  const width = Number.isFinite(viewport.width) ? Math.max(1, viewport.width) : 960
  const height = Number.isFinite(viewport.height) ? Math.max(1, viewport.height) : 560
  return Math.min(3.2, Math.max(1.2, Math.max(200, width - 200) / Math.max(200, height - 200)))
}

function ordered<T extends { sortOrder: number; code: string; assessmentFrameworkNodeId: string }>(
  values: readonly T[],
): T[] {
  return [...values].sort((a, b) =>
    a.sortOrder - b.sortOrder ||
    a.code.localeCompare(b.code, 'en', { numeric: true }) ||
    a.assessmentFrameworkNodeId.localeCompare(b.assessmentFrameworkNodeId, 'en'),
  )
}

/** Bounded concentric rings avoid a single high-count Family inflating every cluster. */
function satellites(count: number, firstRadius: number, nodeRadius: number, gap = 16) {
  const result: { x: number; y: number }[] = []
  let ring = 0
  while (result.length < count) {
    const radius = firstRadius + ring * (nodeRadius * 2 + gap)
    const capacity = Math.max(1, Math.floor(Math.PI /
      Math.asin(Math.min(1, (nodeRadius * 2 + gap) / (2 * radius)))))
    const take = Math.min(capacity, count - result.length)
    for (let index = 0; index < take; index++) {
      const angle = -Math.PI / 2 + 2 * Math.PI * index / take + (ring % 2 ? .12 : 0)
      result.push({ x: Math.cos(angle) * radius, y: Math.sin(angle) * radius })
    }
    ring++
  }
  return result
}

/** Arc-length placement uses each cluster's own extent, not the largest Family's extent. */
function familyPositions(extents: readonly number[], centerExtent: number, aspect: number) {
  if (!extents.length) return []
  const ratio = Math.min(3.2, Math.max(1, Number.isFinite(aspect) ? aspect : 1.8))
  const points = Array.from({ length: 2049 }, (_, index) => {
    const angle = -Math.PI / 2 + index * 2 * Math.PI / 2048
    return { x: Math.cos(angle) * ratio, y: Math.sin(angle), distance: 0 }
  })
  for (let index = 1; index < points.length; index++) {
    const current = points[index]!
    const previous = points[index - 1]!
    current.distance = previous.distance + Math.hypot(current.x - previous.x, current.y - previous.y)
  }
  const perimeter = points[points.length - 1]!.distance
  const weights = extents.map(extent => extent * 2 + 32)
  const total = weights.reduce((sum, weight) => sum + weight, 0)
  let consumed = 0
  const unit = weights.map((weight, index) => {
    const target = ((consumed + weight / 2 - weights[0]! / 2 + total) % total) / total * perimeter
    consumed += weight
    const right = points.findIndex(point => point.distance >= target)
    const next = points[Math.max(1, right)]!
    const previous = points[Math.max(0, right - 1)]!
    const fraction = (target - previous.distance) / Math.max(.000001, next.distance - previous.distance)
    return {
      x: previous.x + (next.x - previous.x) * fraction,
      y: previous.y + (next.y - previous.y) * fraction,
      extent: extents[index]!,
    }
  })
  let scale = Math.max(180, total / perimeter)
  for (let index = 0; index < unit.length; index++) {
    const point = unit[index]!
    scale = Math.max(scale, (centerExtent + point.extent + 44) / Math.hypot(point.x, point.y))
    for (let other = index + 1; other < unit.length; other++) {
      const neighbor = unit[other]!
      scale = Math.max(scale, (point.extent + neighbor.extent + 28) /
        Math.max(.000001, Math.hypot(point.x - neighbor.x, point.y - neighbor.y)))
    }
  }
  return unit.map(point => ({ x: point.x * scale, y: point.y * scale }))
}

/** Only the active hierarchy level contributes nodes or layout extents. */
export function buildAssessmentControlMapOrbitalLayout(
  projection: AssessmentControlMapProjection,
  focus: OrbitalLayoutFocus,
  aspect = 1.8,
): OrbitalLayout {
  const nodes: OrbitalNode[] = []
  const links: OrbitalLayout['links'] = []
  const families = ordered(projection.families)
  const family = focus.level !== 'families'
    ? families.find(item => item.assessmentFrameworkNodeId === focus.familyId)
    : undefined
  const control = focus.level === 'objectives'
    ? projection.controls.find(item => item.assessmentFrameworkNodeId === focus.controlId &&
        (!focus.familyId || item.familyAssessmentNodeId === family?.assessmentFrameworkNodeId))
    : undefined
  const stretch = Math.min(1.8, Math.max(1, Number.isFinite(aspect) ? aspect : 1.8))
  function add(kind: OrbitalNodeKind, id: string | null, familyId: string | null,
    x: number, y: number, radius: number) {
    const key = `${kind}:${id ?? projection.scope.frameworkVersionId}`
    nodes.push({ key, kind, assessmentNodeId: id, familyId, x, y, radius, contextual: false })
    return key
  }

  if (control) {
    const center = add('control', control.assessmentFrameworkNodeId, control.familyAssessmentNodeId, 0, 0, 104)
    const children = ordered(projection.objectives.filter(item =>
      item.controlAssessmentNodeId === control.assessmentFrameworkNodeId &&
      item.familyAssessmentNodeId === control.familyAssessmentNodeId))
    const points = satellites(children.length, 206, 42, 24)
    children.forEach((item, index) => {
      const point = points[index]!
      const key = add('objective', item.assessmentFrameworkNodeId, item.familyAssessmentNodeId,
        point.x * stretch, point.y, 42)
      links.push({ from: center, to: key })
    })
  } else if (family) {
    const center = add('family', family.assessmentFrameworkNodeId, family.assessmentFrameworkNodeId, 0, 0, 128)
    const children = ordered(projection.controls.filter(item =>
      item.familyAssessmentNodeId === family.assessmentFrameworkNodeId))
    const points = satellites(children.length, 216, 48, 24)
    children.forEach((item, index) => {
      const point = points[index]!
      const key = add('control', item.assessmentFrameworkNodeId, family.assessmentFrameworkNodeId,
        point.x * stretch, point.y, 48)
      links.push({ from: center, to: key })
    })
  } else {
    const center = add('framework', null, null, 0, 0, 148)
    // Hidden Controls do not reserve satellite space or force the overview to shrink.
    const points = familyPositions(families.map(() => 98), 148, aspect)
    families.forEach((item, index) => {
      const point = points[index]!
      const key = add('family', item.assessmentFrameworkNodeId, item.assessmentFrameworkNodeId,
        point.x, point.y, 98)
      links.push({ from: center, to: key })
    })
  }

  // Symmetric bounds keep the focal node centered even for odd/small child counts.
  const halfWidth = Math.max(200, ...nodes.map(item => Math.abs(item.x) + item.radius)) + 72
  const halfHeight = Math.max(180, ...nodes.map(item => Math.abs(item.y) + item.radius)) + 72
  return {
    width: halfWidth * 2, height: halfHeight * 2,
    nodes: nodes.map(item => ({ ...item, x: item.x + halfWidth, y: item.y + halfHeight })),
    links,
  }
}
