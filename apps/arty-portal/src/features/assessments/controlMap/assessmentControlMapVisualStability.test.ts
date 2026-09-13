import { describe, expect, it } from 'vitest'
import {
  assessmentControlMapDomainColors, measuredControlMapViewport, controlMapCameraKey, controlMapRevealDelta,
  type ControlMapCanvasLayout,
} from './assessmentControlMapVisualStability'
import { testProjection } from './assessmentControlMapTestFixtures'
import { largeControlMapProjection } from './assessmentControlMapScaleFixtures'
import { buildAssessmentControlMapHalfBubbleLayout } from './assessmentControlMapHalfBubbleLayout'

describe('Control Map stable visual encoding and viewport', () => {
  it('assigns every Domain in the full hierarchy a distinct color', () => {
    const p = largeControlMapProjection()
    const colors = assessmentControlMapDomainColors(p.families)
    expect(colors.size).toBe(14)
    expect(new Set(colors.values()).size).toBe(14)
  })
  it('keeps Domain colors independent of collection ordering', () => {
    const p = largeControlMapProjection()
    expect([...assessmentControlMapDomainColors([...p.families].reverse())])
      .toEqual([...assessmentControlMapDomainColors(p.families)])
  })
  it('does not recolor Domains when status, title or sort order changes', () => {
    const p = largeControlMapProjection()
    expect([...assessmentControlMapDomainColors(p.families.map(f => ({
      ...f, title: 'Changed display label', sortOrder: 400, status: 'in-progress' as const,
    })))]).toEqual([...assessmentControlMapDomainColors(p.families)])
  })
  it('leaves canonical data unchanged and supports arbitrary Framework Domain identities', () => {
    const p = testProjection()
    const families = p.families.map((f, i) => ({ ...f, code: `Custom ${i}`, logicalNodeId: `custom-${i}` }))
    const before = JSON.stringify(families)
    expect(assessmentControlMapDomainColors(families).size).toBe(families.length)
    expect(JSON.stringify(families)).toBe(before)
    expect(assessmentControlMapDomainColors([]).size).toBe(0)
  })
  it('provides deterministic non-repeated swatches beyond the standard palette', () => {
    const f = testProjection().families[0]!
    const families = Array.from({ length: 40 }, (_, i) => ({
      ...f, assessmentFrameworkNodeId: `family-${i}`, frameworkNodeId: `framework-${i}`, logicalNodeId: `logical-${i}`,
    }))
    const colors = assessmentControlMapDomainColors(families)
    expect(new Set(colors.values()).size).toBe(40)
    expect([...colors]).toEqual([...assessmentControlMapDomainColors(families)])
  })
  it('returns the same size object for equivalent fractional measurements', () => {
    const size = { width: 800, height: 500 }
    expect(measuredControlMapViewport(size, 800.99, 500.9)).toBe(size)
  })
  it('ignores hidden, zero, negative and nonfinite viewport measurements', () => {
    const size = { width: 800, height: 500 }
    for (const [width, height] of [[0, 5], [-1, 3], [3, 0], [NaN, 3], [3, Infinity]]) {
      expect(measuredControlMapViewport(size, width!, height!)).toBe(size)
    }
  })
  it('updates actual resizes using integer pixel dimensions', () => {
    expect(measuredControlMapViewport({ width: 800, height: 500 }, 810.7, 510.4)).toEqual({ width: 810, height: 510 })
  })
  it('does not change the camera key when only projection statuses change', () => {
    const p = testProjection()
    const focus = { level: 'controls' as const, familyId: null, controlId: null }
    const original = buildAssessmentControlMapHalfBubbleLayout(p, focus)
    const refreshed = buildAssessmentControlMapHalfBubbleLayout({
      ...p, controls: p.controls.map(c => ({ ...c, status: 'in-progress' as const })),
    }, focus)
    expect(controlMapCameraKey(refreshed)).toBe(controlMapCameraKey(original))
  })
  it('changes the camera key only for geometry or a changed focal point', () => {
    const layout: ControlMapCanvasLayout = {
      width: 500, height: 300, arcs: [], center: { x: 250, y: 150 },
      focusPoint: { x: 250, y: 150 }, nodes: [], links: [],
    }
    expect(controlMapCameraKey({ ...layout, focusPoint: { x: 50, y: 150 } })).not.toBe(controlMapCameraKey(layout))
    expect(controlMapCameraKey({ ...layout, width: 550 })).not.toBe(controlMapCameraKey(layout))
    expect(controlMapCameraKey({ ...layout })).toBe(controlMapCameraKey(layout))
  })
  it('does not scroll when a keyboard target is already within the canvas', () => {
    expect(controlMapRevealDelta(
      { left: 10, top: 20, right: 300, bottom: 400 }, { left: 30, top: 50, right: 80, bottom: 100 },
    )).toEqual({ x: 0, y: 0 })
  })
  it('limits keyboard reveal to the necessary canvas-local displacement', () => {
    const viewport = { left: 10, top: 20, right: 300, bottom: 400 }
    expect(controlMapRevealDelta(viewport, { left: -10, top: 10, right: 30, bottom: 40 })).toEqual({ x: -20, y: -10 })
    expect(controlMapRevealDelta(viewport, { left: 280, top: 390, right: 350, bottom: 460 })).toEqual({ x: 50, y: 60 })
  })
})
