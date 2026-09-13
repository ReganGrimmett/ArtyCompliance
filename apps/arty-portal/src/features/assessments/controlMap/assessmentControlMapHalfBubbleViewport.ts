import type { OrbitalLayout } from './assessmentControlMapOrbitalLayout'

const identifierCollator = new Intl.Collator('en', { numeric: true, sensitivity: 'base' })

/** Display ordering only. Preserve Framework Domain sequence and immutable identities. */
export function compareHalfBubbleControlCodes(
  a: { shortCode: string; code: string; sortOrder: number; assessmentFrameworkNodeId: string },
  b: { shortCode: string; code: string; sortOrder: number; assessmentFrameworkNodeId: string },
) {
  return identifierCollator.compare(a.shortCode || a.code, b.shortCode || b.code) ||
    identifierCollator.compare(a.code, b.code) ||
    a.sortOrder - b.sortOrder ||
    a.assessmentFrameworkNodeId.localeCompare(b.assessmentFrameworkNodeId, 'en')
}

/** Each Domain reads left-to-right in a horizontal row, then continues on the row below. */
export function halfBubbleReadingOrder(a: { x: number; y: number }, b: { x: number; y: number }) {
  return Math.abs(a.y - b.y) > .001 ? a.y - b.y : a.x - b.x
}

/** Half Bubble's 100% is the complete visible extent, not Orbital's readable-size floor. */
export function halfBubbleFittedViewport(
  layout: Pick<OrbitalLayout, 'width' | 'height'>,
  viewport: { width: number; height: number },
  zoom: number,
  fitOverview = false,
) {
  const dimension = (value: number) => Number.isFinite(value) && value > 0 ? value : 1
  const width = dimension(viewport.width)
  const height = dimension(viewport.height)
  const layoutWidth = dimension(layout.width)
  const layoutHeight = dimension(layout.height)
  // Inset protects fixed-pixel strokes at fractional browser page zoom.
  const fit = Math.min(Math.max(1, width - 8) / layoutWidth, Math.max(1, height - 8) / layoutHeight)
  const percent = fitOverview ? 100 : Number.isFinite(zoom) ? Math.max(60, Math.min(160, zoom)) : 100
  const scale = fit * percent / 100
  return { scale, width: layoutWidth * scale, height: layoutHeight * scale }
}

/** Scoped to Half Bubble desktop. The same Dialog/Diagram instances stay mounted. */
export const halfBubbleViewportPaper = {
  width: 'calc(100vw - 24px)',
  height: 'calc(100dvh - 24px)',
  maxWidth: 'none',
  maxHeight: 'calc(100dvh - 24px)',
  m: 1.5,
  borderRadius: 2,
  '& [data-map-header]': {
    flexShrink: 0, display: 'grid',
    gridTemplateColumns: 'minmax(165px, 1fr) auto minmax(180px, 1fr)',
    alignItems: 'center', gap: 1.25, px: 1.5, py: 1.25,
  },
  '& [data-map-header-row]': { display: 'contents' },
  '& [data-map-heading]': { gridColumn: 1, gridRow: 1, minWidth: 0 },
  '& [data-map-subtitle]': { display: 'none' },
  '& [data-map-identity]': {
    display: 'grid', gridTemplateColumns: 'minmax(0, 1fr) auto',
    gridColumn: 3, gridRow: 1, gap: .5, m: 0,
    '& > .MuiChip-root': { maxWidth: '100%', minWidth: 0, m: 0, justifySelf: 'end' },
    '& > .MuiIconButton-root': { gridColumn: 2, gridRow: '1 / span 2', m: 0 },
  },
  '& [data-map-metrics]': {
    gridColumn: 2, gridRow: 1, m: 0, pb: 0, gap: .75,
    '& .MuiPaper-root': { minWidth: 84, px: 1, py: .75 },
    '& .MuiTypography-h6': { fontSize: '1.05rem' },
  },
  '& [data-map-toolbar]': { flexShrink: 0, px: 1.5, py: .75 },
  '& [data-map-toolbar-row]': {
    flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: .75,
    '& > *': { m: '0 !important' },
    '& .MuiTextField-root': { minWidth: 190, flex: '1 1 220px', maxWidth: 440 },
  },
  '& [data-testid="assessment-control-map-visualization-host"]': {
    display: 'flex', flexDirection: 'column', minHeight: 0, overflow: 'hidden',
    '& > .MuiAlert-root': { flexShrink: 0, mx: 1.5, mt: .75 },
  },
  '& [data-map-diagram-host]': { flex: '1 1 0', minHeight: 0, overflow: 'hidden', display: 'flex' },
  '& [data-map-footer]': {
    flexShrink: 0, py: .5, px: 1.5,
    '& [data-map-footer-statuses]': {
      flexWrap: 'nowrap', overflowX: 'auto', minWidth: 0, gap: .5,
      '& .MuiChip-root': { flexShrink: 0 },
    },
    '& [data-map-footer-actions]': { flexShrink: 0 },
  },
  '@media (max-width:1199px)': {
    '& [data-map-header]': { gridTemplateColumns: 'minmax(0, 1fr) auto', gap: .75 },
    '& [data-map-identity]': { gridColumn: 2, maxWidth: 440 },
    '& [data-map-metrics]': { gridColumn: '1 / -1', gridRow: 2, justifyContent: 'flex-start' },
    '& [data-map-footer-statuses]': { display: 'none' },
  },
} as const
