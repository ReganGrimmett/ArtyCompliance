import { describe, expect, it } from 'vitest'
import { halfBubbleAcceptanceProjection } from './assessmentControlMapHalfBubbleAcceptanceFixtures'
import { buildAssessmentControlMapHalfBubbleLayout as build } from './assessmentControlMapHalfBubbleLayout'
import { halfBubbleDetailScope, layoutHalfBubbleLabel } from './assessmentControlMapHalfBubbleDetail'
import { layoutHalfBubbleControlLabel } from './assessmentControlMapHalfBubbleUniform'
import { createAssessmentControlMapPresentationState } from './assessmentControlMapState'
import { filterAssessmentControlMapForView, setAssessmentControlMapLevelForView } from './assessmentControlMapViewActions'

const all = { level: 'controls' as const, familyId: null, controlId: null }
const state = () => ({ ...createAssessmentControlMapPresentationState(null), visualization: 'half-bubble' as const, level: 'controls' as const })
const controls = (l: ReturnType<typeof build>) => l.nodes.filter(n => n.kind === 'control')
const read = (l: ReturnType<typeof build>, familyId: string) => controls(l).filter(n => n.familyId === familyId)
  .sort((a, b) => {
      const ar = Math.hypot(a.x - l.center.x, a.y - l.center.y)
      const br = Math.hypot(b.x - l.center.x, b.y - l.center.y)
      return Math.abs(ar - br) > .000001 ? br - ar : a.x - b.x
    }).map(n => n.assessmentNodeId)

describe('Half Bubble actual reading order, outside clearance and detail scope', () => {
  it('uses an asymmetric 110-Control fixture including two-digit 3.13 suffixes', () => {
    const p = halfBubbleAcceptanceProjection()
    expect(p.families).toHaveLength(14)
    expect(p.controls).toHaveLength(110)
    expect(p.controls.some(c => c.shortCode === '3.13.16')).toBe(true)
  })
  it('assigns natural Control order to concentric outer-to-inner rows in every Domain', () => {
    const p = halfBubbleAcceptanceProjection()
    const l = build(p, all)
    for (const f of p.families) expect(read(l, f.assessmentFrameworkNodeId)).toEqual(p.controls
      .filter(c => c.familyAssessmentNodeId === f.assessmentFrameworkNodeId)
      .sort((a, b) => a.shortCode.localeCompare(b.shortCode, 'en', { numeric: true })).map(c => c.assessmentFrameworkNodeId))
  })
  it('keeps the same explicit reading rule after each Domain is opened', () => {
    const p = halfBubbleAcceptanceProjection()
    for (const f of p.families) {
      const l = build(p, { ...all, familyId: f.assessmentFrameworkNodeId })
      expect(read(l, f.assessmentFrameworkNodeId)).toEqual(p.controls.filter(c => c.familyAssessmentNodeId === f.assessmentFrameworkNodeId)
        .sort((a, b) => a.shortCode.localeCompare(b.shortCode, 'en', { numeric: true })).map(c => c.assessmentFrameworkNodeId))
    }
  })
  it('keeps every outside arc beyond every Control surface with a clearance band', () => {
    const l = build(halfBubbleAcceptanceProjection(), all)
    for (const arc of l.arcs) for (const n of controls(l))
      expect(arc.radius - Math.hypot(n.x - l.center.x, n.y - l.center.y) - n.radius).toBeGreaterThanOrEqual(23.99)
  })
  it('separates neighboring arc strokes rather than drawing overlapping endpoints', () => {
    const l = build(halfBubbleAcceptanceProjection(), all)
    for (let i = 0; i < l.arcs.length - 1; i++) expect(l.arcs[i]!.lineEndAngle).toBeGreaterThan(l.arcs[i + 1]!.lineStartAngle)
  })
  it('places Domain label anchors outside the arc rather than among Control circles', () => {
    const l = build(halfBubbleAcceptanceProjection(), all)
    for (const arc of l.arcs) expect(Math.hypot(arc.labelX - l.center.x, arc.labelY - l.center.y) - arc.radius).toBeGreaterThanOrEqual(41.99)
  })
  it('does not overlap Domain label bounding boxes', () => {
    const l = build(halfBubbleAcceptanceProjection(), all)
    for (let i = 0; i < l.arcs.length; i++) for (const b of l.arcs.slice(i + 1)) {
      const a = l.arcs[i]!
      expect(Math.abs(a.labelX - b.labelX) > (a.code.length + b.code.length) * 9 || Math.abs(a.labelY - b.labelY) > 30).toBe(true)
    }
  })
  it('keeps outside lines clear of the focused Domain Controls as well', () => {
    const p = halfBubbleAcceptanceProjection()
    for (const f of p.families) {
      const l = build(p, { ...all, familyId: f.assessmentFrameworkNodeId })
      for (const arc of l.arcs) for (const n of controls(l))
        expect(arc.radius - Math.hypot(n.x - l.center.x, n.y - l.center.y) - n.radius).toBeGreaterThanOrEqual(23.99)
    }
  })
  it('shows only a single selected Domain without contextual nodes', () => {
    const p = halfBubbleAcceptanceProjection()
    const l = build(p, { ...all, familyId: 'acceptance-family-0' })
    expect(controls(l)).toHaveLength(22)
    expect(new Set(controls(l).map(n => n.familyId))).toEqual(new Set(['acceptance-family-0']))
    expect(l.nodes.some(n => n.contextual)).toBe(false)
  })
  it('frames only the chosen Domain when supplied through a filter', () => {
    const p = halfBubbleAcceptanceProjection()
    const l = build(p, { ...all, familyIds: ['acceptance-family-12'] })
    expect(controls(l)).toHaveLength(16)
    expect(l.arcs.map(a => a.familyId)).toEqual(['acceptance-family-12'])
  })
  it('frames the union of explicitly filtered Domains and no others', () => {
    const p = halfBubbleAcceptanceProjection()
    const l = build(p, { ...all, familyIds: ['acceptance-family-0', 'acceptance-family-12'] })
    expect(controls(l)).toHaveLength(38)
    expect(new Set(controls(l).map(n => n.familyId))).toEqual(new Set(['acceptance-family-0', 'acceptance-family-12']))
  })
  it('does not treat a foreign Domain filter as an unfiltered all-Control view', () => {
    const l = build(halfBubbleAcceptanceProjection(), { ...all, familyIds: ['foreign-domain'] })
    expect(controls(l)).toHaveLength(0)
  })
  it('does not broaden an invalid explicit Domain focus to all Controls', () => {
    expect(controls(build(halfBubbleAcceptanceProjection(), { ...all, familyId: 'foreign-domain' }))).toHaveLength(0)
  })
  it('preserves every digit and separator when fitting a long numeric identifier', () => {
    const fitted = layoutHalfBubbleControlLabel('3.13.16', 40)
    expect(fitted.lines.join('')).toBe('3.13.16')
    expect(fitted.lines).toEqual(['3.13.16'])
  })
  it('keeps short labels on one line when their measured width fits', () => {
    expect(layoutHalfBubbleControlLabel('3.1.1', 40, 26, (text, size) => text.length * size * .4).lines).toEqual(['3.1.1'])
  })
  it('preserves a long non-CMMC identifier without ellipsis or code substitution', () => {
    const code = 'NIST-AC-1234(10)'
    expect(layoutHalfBubbleControlLabel(code, 40).lines.join('')).toBe(code)
  })
  it('fits the complete text rectangle inside the circle using measured widths', () => {
    const measure = (text: string, size: number) => text.length * size * .66
    for (const label of ['3.1.1', '3.13.16', 'LONG-CONTROL-12345']) {
      const v = layoutHalfBubbleControlLabel(label, 40, 26, measure)
      const w = Math.max(...v.lines.map(line => measure(line, v.fontSize)))
      const h = (v.lines.length - 1) * v.lineHeight + v.fontSize
      expect(Math.hypot(w / 2, h / 2)).toBeLessThanOrEqual(34.001)
    }
  })
  it('fits long hub text without dropping the Framework name', () => {
    const name = 'Synthetic governance and assurance Framework'
    const v = layoutHalfBubbleLabel([name, '110 Controls'], 96)
    expect(v.lines.join('').replace(/\s/g, '')).toContain(name.replace(/\s/g, ''))
    expect(v.lines.join(' ')).toContain(name)
    expect(v.lines.join(' ')).toContain('110 Controls')
  })
  it('focuses the pinned Controls Domain in a compact workspace', () => {
    const p = halfBubbleAcceptanceProjection()
    const selected = p.controls.find(c => c.shortCode === '3.13.16')!
    expect(halfBubbleDetailScope(p, { ...state(), focusedControlAssessmentNodeId: selected.assessmentFrameworkNodeId }, true).familyId)
      .toBe(selected.familyAssessmentNodeId)
  })
  it('does not change the desktop all-Control view simply because a Control is pinned', () => {
    const p = halfBubbleAcceptanceProjection()
    expect(halfBubbleDetailScope(p, { ...state(), focusedControlAssessmentNodeId: p.controls[0]!.assessmentFrameworkNodeId }, false).familyId).toBeNull()
  })
  it('does not change compact geometry when the pointer merely hovers another Domain', () => {
    const p = halfBubbleAcceptanceProjection()
    expect(halfBubbleDetailScope(p, { ...state(), hoveredControlAssessmentNodeId: p.controls[0]!.assessmentFrameworkNodeId }, true).familyId).toBeNull()
  })
  it('prioritizes explicit Domain selection over compact remembered Control context', () => {
    const p = halfBubbleAcceptanceProjection()
    expect(halfBubbleDetailScope(p, { ...state(), focusedFamilyAssessmentNodeId: 'acceptance-family-12',
      focusedControlAssessmentNodeId: p.controls[0]!.assessmentFrameworkNodeId }, true).familyId).toBe('acceptance-family-12')
  })
  it('clears a stale preview and synchronizes focus when the Domain filter changes', () => {
    const p = halfBubbleAcceptanceProjection()
    const s = { ...state(), focusedFamilyAssessmentNodeId: 'acceptance-family-0', focusedControlAssessmentNodeId: 'acceptance-control-0' }
    const next = filterAssessmentControlMapForView(s, { ...s.filters, familyAssessmentNodeIds: ['acceptance-family-12'] }, p)
    expect(next.focusedFamilyAssessmentNodeId).toBe('acceptance-family-12')
    expect(next.focusedControlAssessmentNodeId).toBeNull()
    expect(next.hoveredControlAssessmentNodeId).toBeNull()
  })
  it('lets All Controls exit compact focus while retaining non-Domain analytical filters', () => {
    const p = halfBubbleAcceptanceProjection()
    const s = { ...state(), focusedControlAssessmentNodeId: 'acceptance-control-0', search: 'test',
      filters: { ...state().filters, familyAssessmentNodeIds: ['acceptance-family-0'], assessmentMethods: ['Examine'] } }
    const next = setAssessmentControlMapLevelForView(s, 'controls', p)
    expect(next.focusedControlAssessmentNodeId).toBeNull()
    expect(next.filters.familyAssessmentNodeIds).toEqual([])
    expect(next.filters.assessmentMethods).toEqual(['Examine'])
    expect(next.search).toBe('test')
  })
})
