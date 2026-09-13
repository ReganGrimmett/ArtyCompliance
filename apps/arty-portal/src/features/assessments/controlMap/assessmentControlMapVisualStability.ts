import type { AssessmentControlMapFamily } from './assessmentControlMapModel'
import type { HalfBubbleArc } from './assessmentControlMapHalfBubbleLayout'
import type { OrbitalLayout } from './assessmentControlMapOrbitalLayout'

export type ControlMapCanvasLayout = OrbitalLayout & {
  arcs: readonly HalfBubbleArc[]
  center: { x: number; y: number }
  focusPoint: { x: number; y: number }
}
export type ControlMapColorEncoding = 'domain' | 'status'

/** Presentation palette only; no Framework-specific identities or compliance semantics. */
const domainPalette = [
  '#2266B0', '#20856A', '#8654B4', '#BC4B61', '#178395', '#9F681B', '#555BB5',
  '#AF458F', '#657D2E', '#476F85', '#B45E30', '#725890', '#277D42', '#3A60CD',
  '#9D5145', '#627395', '#A57028', '#247776', '#9B4DA0', '#734BA5',
] as const

export function assessmentControlMapDomainColors(
  families: readonly AssessmentControlMapFamily[],
): ReadonlyMap<string, string> {
  const ordered = [...families].sort((a, b) =>
    a.logicalNodeId.localeCompare(b.logicalNodeId, 'en') ||
    a.frameworkNodeId.localeCompare(b.frameworkNodeId, 'en') ||
    a.assessmentFrameworkNodeId.localeCompare(b.assessmentFrameworkNodeId, 'en'))
  const colors = new Map<string, string>()
  for (const [index, family] of ordered.entries()) {
    // Beyond the palette, labels and grouping still identify every Domain;
    // a deterministic generated hue avoids cycling through identical swatches.
    colors.set(family.assessmentFrameworkNodeId, domainPalette[index] ??
      `hsl(${((index * 137.508) % 360).toFixed(3)}, 52%, 38%)`)
  }
  return colors
}

/** Ignore hidden/invalid measurements; quantize fractional dimensions before React state updates. */
export function measuredControlMapViewport(
  current: { width: number; height: number }, width: number, height: number,
) {
  if (!Number.isFinite(width) || !Number.isFinite(height) || width < 1 || height < 1) return current
  const next = { width: Math.floor(width), height: Math.floor(height) }
  return next.width === current.width && next.height === current.height ? current : next
}

/** Hover, selection rings, labels and statuses are deliberately excluded from camera changes. */
export function controlMapCameraKey(layout: ControlMapCanvasLayout) {
  return JSON.stringify([
    layout.width, layout.height, layout.focusPoint.x, layout.focusPoint.y,
    layout.nodes.map(node => [node.key, node.x, node.y, node.radius]),
  ])
}

export function controlMapRevealDelta(
  viewport: { left: number; top: number; right: number; bottom: number },
  target: { left: number; top: number; right: number; bottom: number },
) {
  return {
    x: target.left < viewport.left ? target.left - viewport.left :
      target.right > viewport.right ? target.right - viewport.right : 0,
    y: target.top < viewport.top ? target.top - viewport.top :
      target.bottom > viewport.bottom ? target.bottom - viewport.bottom : 0,
  }
}
