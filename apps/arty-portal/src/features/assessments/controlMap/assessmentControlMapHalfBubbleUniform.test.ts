import { describe, expect, it } from 'vitest'
import { packUniformHalfBubbleSeats, layoutHalfBubbleControlLabel } from './assessmentControlMapHalfBubbleUniform'
import { halfBubbleAcceptanceProjection } from './assessmentControlMapHalfBubbleAcceptanceFixtures'
import { buildAssessmentControlMapHalfBubbleLayout as build } from './assessmentControlMapHalfBubbleLayout'
import { layoutHalfBubbleLabel } from './assessmentControlMapHalfBubbleDetail'

const all = { level: 'controls' as const, familyId: null, controlId: null }
const pitch = 92
const minimumOrbit = 156
const key = (x: number, y: number) => `${x.toFixed(6)}:${y.toFixed(6)}`

/** Every concentric row is fully populated and evenly spaced from pi to zero. */
function assertNoInteriorHoles(count: number) {
  const { points } = packUniformHalfBubbleSeats(count, 40, minimumOrbit)
  const rings = new Map<string, typeof points>()
  for (const point of points) {
    const id = point.orbit.toFixed(6)
    const row = rings.get(id) ?? []
    row.push(point)
    rings.set(id, row)
  }
  for (const row of rings.values()) {
    row.sort((a, b) => a.x - b.x)
    expect(row.length).toBeGreaterThanOrEqual(2)
    const orbit = row[0]!.orbit
    for (let index = 0; index < row.length; index++) {
      const angle = Math.PI * (1 - index / (row.length - 1))
      expect(row[index]!.x).toBeCloseTo(orbit * Math.cos(angle), 6)
      expect(row[index]!.y).toBeCloseTo(-orbit * Math.sin(angle), 6)
      expect(row[index]!.x).toBeCloseTo(-row[row.length - 1 - index]!.x, 6)
      expect(row[index]!.y).toBeCloseTo(row[row.length - 1 - index]!.y, 6)
    }
  }
}

describe('Half Bubble uniform packed seats and indivisible Control identifiers', () => {
  it('occupies complete semicircular rows rather than sampling holes through a larger grid', () => {
    assertNoInteriorHoles(110)
  })
  it('packs asymmetric counts into symmetric complete rows in overview and focused Domains', () => {
    for (const count of [4, 7, 16, 22, 38, 97, 111, 320]) assertNoInteriorHoles(count)
  })
  it('creates exactly the requested number of unique seats', () => {
    for (let count = 0; count <= 160; count++) {
      const { points } = packUniformHalfBubbleSeats(count, 40, minimumOrbit)
      expect(points).toHaveLength(count)
      expect(new Set(points.map(p => key(p.x, p.y))).size).toBe(count)
    }
  })
  it('keeps concentric row pitch regular and prevents bubble collisions', () => {
    const { points } = packUniformHalfBubbleSeats(110, 40, minimumOrbit)
    const radii = [...new Set(points.map(p => p.orbit))].sort((a, b) => a - b)
    expect(radii.length).toBeGreaterThan(1)
    const radialPitch = radii[1]! - radii[0]!
    expect(radialPitch).toBeGreaterThanOrEqual(pitch - .000001)
    for (let index = 1; index < radii.length; index++)
      expect(radii[index]! - radii[index - 1]!).toBeCloseTo(radialPitch, 6)
    for (let i = 0; i < points.length; i++) for (const b of points.slice(i + 1)) {
      const a = points[i]!
      expect(Math.hypot(a.x - b.x, a.y - b.y)).toBeGreaterThanOrEqual(pitch - .000001)
    }
    assertNoInteriorHoles(110)
  })
  it('keeps the hub clearance as the only intentional interior opening', () => {
    const { points } = packUniformHalfBubbleSeats(110, 40, minimumOrbit)
    for (const point of points) expect(point.orbit).toBeGreaterThanOrEqual(minimumOrbit - .000001)
    assertNoInteriorHoles(110)
  })
  it('centers a single-Control Domain above the hub', () => {
    const { points } = packUniformHalfBubbleSeats(1, 40, minimumOrbit)
    expect(points[0]).toMatchObject({ x: 0, y: -minimumOrbit })
  })
  it('uses equal Control radii and preserves all immutable Control identities', () => {
    const p = halfBubbleAcceptanceProjection()
    const before = JSON.stringify(p)
    const controls = build(p, all).nodes.filter(n => n.kind === 'control')
    expect(new Set(controls.map(n => n.radius))).toEqual(new Set([40]))
    expect(controls.map(n => n.assessmentNodeId).sort()).toEqual(p.controls.map(c => c.assessmentFrameworkNodeId).sort())
    expect(JSON.stringify(p)).toBe(before)
  })
  it('retains the focused Domain and multi-Domain filter boundaries', () => {
    const p = halfBubbleAcceptanceProjection()
    const focused = build(p, { ...all, familyId: 'acceptance-family-0' })
    expect(focused.nodes.filter(n => n.kind === 'control')).toHaveLength(22)
    expect(focused.arcs.map(a => a.familyId)).toEqual(['acceptance-family-0'])
    const filtered = build(p, { ...all, familyIds: ['acceptance-family-0', 'acceptance-family-12'] })
    expect(filtered.nodes.filter(n => n.kind === 'control')).toHaveLength(38)
    expect(filtered.nodes.some(n => n.contextual)).toBe(false)
  })
  it('retains numeric outer-to-inner arc reading order after concentric packing', () => {
    const p = halfBubbleAcceptanceProjection()
    const l = build(p, all)
    for (const family of p.families) {
      const actual = l.nodes.filter(n => n.kind === 'control' && n.familyId === family.assessmentFrameworkNodeId)
        .sort((a, b) => {
      const ar = Math.hypot(a.x - l.center.x, a.y - l.center.y)
      const br = Math.hypot(b.x - l.center.x, b.y - l.center.y)
      return Math.abs(ar - br) > .000001 ? br - ar : a.x - b.x
    }).map(n => n.assessmentNodeId)
      const expected = p.controls.filter(c => c.familyAssessmentNodeId === family.assessmentFrameworkNodeId)
        .sort((a, b) => a.shortCode.localeCompare(b.shortCode, 'en', { numeric: true })).map(c => c.assessmentFrameworkNodeId)
      expect(actual).toEqual(expected)
    }
  })
  it('keeps 3.1.20 on one line without truncation', () => {
    expect(layoutHalfBubbleControlLabel('3.1.20', 40).lines).toEqual(['3.1.20'])
  })
  it('keeps every long numeric Control identifier on one line', () => {
    for (const code of ['3.13.16', '3.14.7', '3.1.22', '12.123.456'])
      expect(layoutHalfBubbleControlLabel(code, 40).lines).toEqual([code])
  })
  it('fits measured single-line text into the same fixed circle', () => {
    const measure = (text: string, size: number) => text.length * size * .68
    for (const code of ['3.1.1', '3.1.20', '3.13.16', 'CUSTOM-12345(10)']) {
      const label = layoutHalfBubbleControlLabel(code, 40, 26, measure)
      expect(label.lines).toEqual([code])
      expect(label.fontSize).toBeGreaterThan(0)
      expect(label.fontSize).toBeLessThanOrEqual(26)
      expect(Math.hypot(measure(code, label.fontSize) / 2, label.fontSize * .62)).toBeLessThanOrEqual(34.00001)
    }
  })
  it('rejects invalid geometry and keeps fallback text measurements finite', () => {
    for (const count of [-1, .5, NaN, Infinity]) expect(() => packUniformHalfBubbleSeats(count, 40, 156)).toThrow()
    expect(() => packUniformHalfBubbleSeats(10, 0, 156)).toThrow()
    expect(() => packUniformHalfBubbleSeats(10, 40, NaN)).toThrow()
    const label = layoutHalfBubbleControlLabel('AC-123(4)', 40, 26, () => NaN)
    expect(label.lines).toEqual(['AC-123(4)'])
    expect(Number.isFinite(label.fontSize)).toBe(true)
  })
  it('keeps complete multiline Framework hub text separate from Control label fitting', () => {
    const name = 'Synthetic governance and assurance Framework'
    const label = layoutHalfBubbleLabel([name, '110 Controls'], 96)
    expect(label.lines.length).toBeGreaterThan(1)
    expect(label.lines.join('').replace(/\s/g, '')).toContain(name.replace(/\s/g, ''))
    expect(layoutHalfBubbleControlLabel('3.1.20', 40).lines).toHaveLength(1)
  })
})
