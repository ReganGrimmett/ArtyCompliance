import { describe, expect, it } from 'vitest'
import { buildAssessmentControlMapHalfBubbleLayout as build } from './assessmentControlMapHalfBubbleLayout'
import { halfBubbleFittedViewport as assessmentControlMapViewport } from './assessmentControlMapHalfBubbleViewport'
import { testProjection } from './assessmentControlMapTestFixtures'
import { largeControlMapProjection } from './assessmentControlMapScaleFixtures'
import type { OrbitalLayoutFocus } from './assessmentControlMapOrbitalLayout'

const all: OrbitalLayoutFocus = { level: 'controls', familyId: null, controlId: null }
const focus: OrbitalLayoutFocus = { ...all, familyId: 'family-ac' }
const controls = (value: ReturnType<typeof build>) => value.nodes.filter(item => item.kind === 'control')
function collisionFree(value: ReturnType<typeof build>) {
  for (let index = 0; index < value.nodes.length; index++) {
    const a = value.nodes[index]!
    for (const b of value.nodes.slice(index + 1))
      expect(Math.hypot(a.x - b.x, a.y - b.y)).toBeGreaterThanOrEqual(a.radius + b.radius - .001)
  }
}

describe('Half Bubble deterministic canonical geometry', () => {
  it('renders each authorized Control exactly once without Objective satellites', () => {
    const p = testProjection()
    const l = build(p, all)
    expect(controls(l).map(item => item.assessmentNodeId)).toEqual(p.controls.map(item => item.assessmentFrameworkNodeId))
    expect(l.nodes.filter(item => item.kind === 'objective')).toHaveLength(0)
  })
  it('puts Control centers on or above the semicircle baseline around the Framework', () => {
    const l = build(testProjection(), all)
    for (const node of controls(l)) expect(node.y).toBeLessThanOrEqual(l.center.y)
  })
  it('is invariant to source collection ordering', () => {
    const p = largeControlMapProjection()
    expect(build({ ...p, families: [...p.families].reverse(), controls: [...p.controls].reverse() }, all))
      .toEqual(build(p, all))
  })
  it('never sorts seats by status or evidence state', () => {
    const p = testProjection()
    expect(build({ ...p, controls: p.controls.map(item => ({ ...item, status: 'not-started' as const, evidenceRequestStatuses: [] })) }, all))
      .toEqual(build(p, all))
  })
  it('does not mutate the canonical projection', () => {
    const p = largeControlMapProjection()
    const before = JSON.stringify(p)
    build(p, { ...all, familyId: p.families[0]!.assessmentFrameworkNodeId })
    expect(JSON.stringify(p)).toBe(before)
  })
  it('renders all 110 synthetic Controls in multiple rows with readable uniform radii', () => {
    const l = build(largeControlMapProjection(), all)
    expect(controls(l)).toHaveLength(110)
    expect(new Set(controls(l).map(item => item.radius)).size).toBe(1)
    const rowRadii = controls(l).map(item => Math.round(Math.hypot(item.x - l.center.x, item.y - l.center.y)))
    expect(new Set(rowRadii).size).toBeGreaterThan(1)
  })
  it('keeps each Domain in a contiguous angular sector', () => {
    const l = build(largeControlMapProjection(), all)
    const sequence = controls(l).map(item => item.familyId)
    const groups = sequence.filter((id, index) => id !== sequence[index - 1])
    expect(groups).toHaveLength(14)
    expect(new Set(groups).size).toBe(14)
    for (const arc of l.arcs) {
      for (const item of controls(l).filter(node => node.familyId === arc.familyId)) {
        const angle = Math.atan2(l.center.y - item.y, item.x - l.center.x)
        expect(angle).toBeLessThanOrEqual(arc.startAngle + .000001)
        expect(angle).toBeGreaterThanOrEqual(arc.endAngle - .000001)
      }
    }
  })
  it('provides a canonical clickable arc label for every populated Domain', () => {
    const p = testProjection()
    const l = build(p, all)
    expect(l.arcs.map(item => item.title)).toEqual(p.families.map(item => item.title))
    expect(l.arcs.map(item => item.familyId)).toEqual(p.families.map(item => item.assessmentFrameworkNodeId))
  })
  it('renders only Domain bubbles in Families level', () => {
    const l = build(largeControlMapProjection(), { ...all, level: 'families' })
    expect(l.nodes.filter(item => item.kind === 'family')).toHaveLength(14)
    expect(controls(l)).toHaveLength(0)
    expect(l.arcs).toHaveLength(0)
  })
  it('focuses only the selected Domain and excludes unrelated Controls', () => {
    const l = build(testProjection(), focus)
    expect(controls(l)).toHaveLength(1)
    expect(controls(l)[0]?.assessmentNodeId).toBe('control-311')
    expect(controls(l).every(item => !item.contextual)).toBe(true)
    expect(l.nodes.find(item => item.kind === 'family')?.assessmentNodeId).toBe('family-ac')
  })
  it('bounds only the 22-Control Domain rather than reserving contextual rings', () => {
    const p = largeControlMapProjection()
    const l = build(p, { ...all, familyId: 'large-family-0' })
    expect(controls(l)).toHaveLength(22)
    expect(l.nodes.some(item => item.contextual)).toBe(false)
    expect(l.arcs.map(item => item.familyId)).toEqual(['large-family-0'])
    expect(l.width).toBeLessThan(build(p, all).width)
  })
  it('restores the complete normal-colored geometry after clearing Domain focus', () => {
    const p = testProjection()
    build(p, focus)
    expect(build(p, all)).toEqual(build(testProjection(), all))
    expect(controls(build(p, all)).every(item => !item.contextual)).toBe(true)
  })
  it('renders exactly the selected Controls Objectives', () => {
    const l = build(testProjection(), { level: 'objectives', familyId: 'family-ac', controlId: 'control-311' })
    expect(l.nodes.filter(item => item.kind === 'objective').map(item => item.assessmentNodeId))
      .toEqual(['objective-a', 'objective-b'])
    expect(l.nodes.some(item => item.assessmentNodeId === 'objective-c')).toBe(false)
  })
  it('rejects a mismatched Domain and Control in Objective level', () => {
    const l = build(testProjection(), { level: 'objectives', familyId: 'family-au', controlId: 'control-311' })
    expect(l.nodes.filter(item => item.kind === 'objective')).toHaveLength(0)
  })
  it('does not substitute an arbitrary Control when Objective focus is missing', () => {
    const l = build(testProjection(), { ...all, level: 'objectives' })
    expect(l.nodes.filter(item => item.kind === 'objective' || item.kind === 'control')).toHaveLength(0)
  })
  it('fails closed for a Control without an authorized Domain', () => {
    const p = testProjection()
    expect(() => build({ ...p, families: [] }, all)).toThrow('authorized Assessment Domain')
  })
  it('has finite nonzero bounds for an empty hierarchy', () => {
    const p = testProjection()
    const l = build({ ...p, families: [], controls: [], objectives: [] }, all)
    expect(l.width).toBeGreaterThan(0)
    expect(l.height).toBeGreaterThan(0)
    expect(l.nodes).toHaveLength(1)
  })
  it('bounds every Control and arc label in overview and focus layouts', () => {
    const p = largeControlMapProjection()
    for (const familyId of [null, ...p.families.map(item => item.assessmentFrameworkNodeId)]) {
      const l = build(p, { ...all, familyId })
      for (const item of l.nodes) {
        expect(item.x - item.radius).toBeGreaterThanOrEqual(0)
        expect(item.x + item.radius).toBeLessThanOrEqual(l.width)
        expect(item.y - item.radius).toBeGreaterThanOrEqual(0)
        expect(item.y + item.radius).toBeLessThanOrEqual(l.height)
      }
      for (const arc of l.arcs) {
        expect(arc.labelX).toBeGreaterThanOrEqual(0)
        expect(arc.labelX).toBeLessThanOrEqual(l.width)
        expect(arc.labelY).toBeGreaterThanOrEqual(0)
      }
    }
  })
  it('prevents bubble collisions in full, Family and Objective views', () => {
    const p = largeControlMapProjection()
    for (const level of ['families', 'controls', 'objectives'] as const)
      collisionFree(build(p, { level, familyId: 'large-family-0', controlId: 'large-control-0' }))
    collisionFree(build(p, all))
  })
  it('fits the complete Half Bubble at default zoom and preserves explicit zoom', () => {
    const l = build(largeControlMapProjection(), all)
    const readable = assessmentControlMapViewport(l, { width: 680, height: 460 }, 100, false)
    const fit = assessmentControlMapViewport(l, { width: 680, height: 460 }, 100, true)
    expect(readable.width).toBeLessThanOrEqual(680.001)
    expect(readable.height).toBeLessThanOrEqual(460.001)
    expect(assessmentControlMapViewport(l, { width: 680, height: 460 }, 120, false).scale)
      .toBeCloseTo(readable.scale * 1.2)
    expect(fit.width).toBeLessThanOrEqual(680.001)
    expect(fit.height).toBeLessThanOrEqual(460.001)
    expect(readable.scale).toBeGreaterThanOrEqual(fit.scale)
  })
})


function visualDomainOrder(layout: ReturnType<typeof build>, familyId: string) {
  return layout.nodes.filter(item => item.kind === 'control' && item.familyId === familyId)
    .sort((a, b) => {
      const ar = Math.hypot(a.x - layout.center.x, a.y - layout.center.y)
      const br = Math.hypot(b.x - layout.center.x, b.y - layout.center.y)
      return Math.abs(ar - br) > .000001 ? br - ar : a.x - b.x
    })
    .map(item => item.assessmentNodeId)
}
function orderedDomainIds(p: ReturnType<typeof largeControlMapProjection>, familyId: string) {
  return p.controls.filter(item => item.familyAssessmentNodeId === familyId)
    .sort((a, b) => a.shortCode.localeCompare(b.shortCode, 'en', { numeric: true }) ||
      a.assessmentFrameworkNodeId.localeCompare(b.assessmentFrameworkNodeId))
    .map(item => item.assessmentFrameworkNodeId)
}

describe('Half Bubble spatial reading sequence', () => {
  it('numbers every Domain left to right along the outer arc then inward', () => {
    const p = largeControlMapProjection()
    const l = build(p, all)
    for (const f of p.families) expect(visualDomainOrder(l, f.assessmentFrameworkNodeId))
      .toEqual(orderedDomainIds(p, f.assessmentFrameworkNodeId))
  })
  it('keeps the same reading sequence in the focused Domain', () => {
    const p = largeControlMapProjection()
    const id = p.families[0]!.assessmentFrameworkNodeId
    expect(visualDomainOrder(build(p, { ...all, familyId: id }), id)).toEqual(orderedDomainIds(p, id))
  })
  it('excludes every other Domain while keeping the focused Domain sequence complete', () => {
    const p = largeControlMapProjection()
    const l = build(p, { ...all, familyId: p.families[0]!.assessmentFrameworkNodeId })
    for (const f of p.families.slice(1)) expect(visualDomainOrder(l, f.assessmentFrameworkNodeId)).toEqual([])
    expect(visualDomainOrder(l, p.families[0]!.assessmentFrameworkNodeId))
      .toEqual(orderedDomainIds(p, p.families[0]!.assessmentFrameworkNodeId))
  })
  it('does not let arbitrary imported sortOrder scramble display identifiers', () => {
    const original = largeControlMapProjection()
    const p = { ...original, controls: original.controls.map((item, index) => ({ ...item, sortOrder: -index })) }
    const l = build(p, all)
    for (const f of p.families) expect(visualDomainOrder(l, f.assessmentFrameworkNodeId))
      .toEqual(orderedDomainIds(p, f.assessmentFrameworkNodeId))
  })
  it('retains the Framework-defined Domain ordering rather than sorting Domains by color', () => {
    const p = largeControlMapProjection()
    const l = build(p, all)
    expect(l.arcs.map(item => item.familyId)).toEqual(p.families.map(item => item.assessmentFrameworkNodeId))
  })
  it('keeps sequential geometry invariant under shuffled source arrays', () => {
    const p = largeControlMapProjection()
    expect(build({ ...p, controls: [...p.controls].reverse(), families: [...p.families].reverse() }, all))
      .toEqual(build(p, all))
  })
  it('keeps positions stable when only status or Evidence Request data changes', () => {
    const p = largeControlMapProjection()
    const updated = { ...p, controls: p.controls.map(item => ({ ...item,
      status: 'not-started' as const, evidenceRequestStatuses: ['Submitted'] })) }
    expect(build(updated, all)).toEqual(build(p, all))
  })
  it('preserves all Control identities and canonical counts without mutating source', () => {
    const p = largeControlMapProjection()
    const before = JSON.stringify(p)
    const ids = controls(build(p, all)).map(item => item.assessmentNodeId)
    expect(new Set(ids).size).toBe(110)
    expect(ids.slice().sort()).toEqual(p.controls.map(item => item.assessmentFrameworkNodeId).sort())
    expect(JSON.stringify(p)).toBe(before)
  })
  it('retains collision-free seats after assigning numbers to visual rows', () => {
    const p = largeControlMapProjection()
    collisionFree(build(p, all))
    for (const f of p.families) collisionFree(build(p, { ...all, familyId: f.assessmentFrameworkNodeId }))
  })
  it('does not move a Control outside its Domain sector when resequencing rows', () => {
    const l = build(largeControlMapProjection(), all)
    for (const arc of l.arcs) for (const item of controls(l).filter(n => n.familyId === arc.familyId)) {
      const angle = Math.atan2(l.center.y - item.y, item.x - l.center.x)
      expect(angle).toBeLessThanOrEqual(arc.startAngle + .000001)
      expect(angle).toBeGreaterThanOrEqual(arc.endAngle - .000001)
    }
  })
})
