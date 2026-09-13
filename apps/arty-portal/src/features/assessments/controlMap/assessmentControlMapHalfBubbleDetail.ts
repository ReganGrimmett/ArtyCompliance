import type { AssessmentControlMapProjection } from './assessmentControlMapModel'
import type { AssessmentControlMapPresentationState } from './assessmentControlMapState'

export type HalfBubbleTextMeasure = (text: string, fontSize: number) => number
export type HalfBubbleLabelLayout = { lines: string[]; fontSize: number; lineHeight: number }

/** View-only scope. A selected Domain replaces unrelated branches; it never edits the projection. */
export function halfBubbleDetailScope(
  projection: AssessmentControlMapProjection,
  presentation: AssessmentControlMapPresentationState,
  compact: boolean,
) {
  const filterIds = [...new Set(presentation.filters.familyAssessmentNodeIds)]
  const pinned = projection.controls.find(c => c.assessmentFrameworkNodeId === presentation.focusedControlAssessmentNodeId)
  const permitted = (familyId: string) => filterIds.length === 0 || filterIds.includes(familyId)
  const familyId = presentation.level === 'families' ? null
    : presentation.focusedFamilyAssessmentNodeId
      ?? (filterIds.length === 1 ? filterIds[0]!
        : compact && pinned && permitted(pinned.familyAssessmentNodeId) ? pinned.familyAssessmentNodeId : null)
  return { familyId, filterIds }
}

/** Use measured glyph widths in the browser; the deterministic fallback also works in SSR. */
export function layoutHalfBubbleLabel(
  sourceLines: readonly string[],
  radius: number,
  preferredSize = 26,
  measure: HalfBubbleTextMeasure = (text, size) => Array.from(text).reduce((width, character) =>
    width + (/^[ilI1.,:;| ]$/.test(character) ? .36 : /^[MW@#]$/.test(character) ? .95 : .68) * size, 0),
): HalfBubbleLabelLayout {
  const safeRadius = Math.max(1, Number.isFinite(radius) ? radius - 6 : 1)
  const preferred = Math.max(1, Number.isFinite(preferredSize) ? preferredSize : 24)
  // Hub labels may wrap between words, but never split a word into fragments.
  // Oversized words are retained intact and handled by the final font-size fit.
  const widthAtPreferred = safeRadius * 1.85
  const lines: string[] = []
  for (const source of sourceLines) {
    let line = ''
    for (const word of source.trim().split(/\s+/).filter(Boolean)) {
      const candidate = line ? `${line} ${word}` : word
      if (line && measure(candidate, preferred) > widthAtPreferred) {
        lines.push(line)
        line = word
      } else line = candidate
    }
    if (line) lines.push(line)
  }
  if (!lines.length) lines.push('')
  // The entire text rectangle, not just the longest baseline, must fit in the circle.
  const measuredWidth = Math.max(...lines.map(line => measure(line, preferred)), 1)
  const measuredHeight = Math.max(preferred, (lines.length - 1) * preferred * 1.14 + preferred)
  const factor = Math.min(1, safeRadius / Math.hypot(measuredWidth / 2, measuredHeight / 2))
  const fontSize = preferred * factor
  return { lines, fontSize, lineHeight: fontSize * 1.14 }
}
