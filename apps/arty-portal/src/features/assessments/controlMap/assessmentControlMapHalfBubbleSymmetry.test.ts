import { describe, expect, it } from 'vitest'
import { packUniformHalfBubbleSeats as pack, type HalfBubbleUniformSeat } from './assessmentControlMapHalfBubbleUniform'
import { halfBubbleAcceptanceProjection } from './assessmentControlMapHalfBubbleAcceptanceFixtures'
import { buildAssessmentControlMapHalfBubbleLayout as build } from './assessmentControlMapHalfBubbleLayout'

const all = { level: 'controls' as const, familyId: null, controlId: null }
const key = (point: HalfBubbleUniformSeat) => `${point.x.toFixed(5)}:${point.y.toFixed(5)}`
function rows(points: HalfBubbleUniformSeat[]) {
  const result = new Map<string, HalfBubbleUniformSeat[]>()
  for (const point of points) {
    const id = point.orbit.toFixed(6)
    const row = result.get(id) ?? []
    row.push(point)
    result.set(id, row)
  }
  return [...result.values()].map(row => row.sort((a, b) => a.x - b.x))
    .sort((a, b) => a[0]!.orbit - b[0]!.orbit)
}
function symmetric(points: HalfBubbleUniformSeat[]) {
  for (const row of rows(points)) for (let index = 0; index < row.length; index++) {
    const a = row[index]!
    const b = row[row.length - index - 1]!
    expect(a.x).toBeCloseTo(-b.x, 6)
    expect(a.y).toBeCloseTo(b.y, 6)
  }
}
function complete(points: HalfBubbleUniformSeat[]) {
  for (const row of rows(points)) {
    if (row.length === 1) {
      expect(row[0]!.x).toBe(0)
      continue
    }
    const orbit = row[0]!.orbit
    expect(row[0]!.x).toBeCloseTo(-orbit, 6)
    expect(row[row.length - 1]!.x).toBeCloseTo(orbit, 6)
    expect(row[0]!.y).toBe(0)
    expect(row[row.length - 1]!.y).toBe(0)
    for (let index = 0; index < row.length; index++) {
      const angle = Math.PI * (1 - index / (row.length - 1))
      expect(row[index]!.x).toBeCloseTo(orbit * Math.cos(angle), 6)
      expect(row[index]!.y).toBeCloseTo(-orbit * Math.sin(angle), 6)
    }
  }
}
function collisionFree(points: HalfBubbleUniformSeat[], pitch = 92) {
  for (let i = 0; i < points.length; i++) for (const b of points.slice(i + 1)) {
    const a = points[i]!
    expect(Math.hypot(a.x - b.x, a.y - b.y)).toBeGreaterThanOrEqual(pitch - .000001)
  }
}

describe('Step 239G.R6 exact semicircular symmetry', () => {
  it('creates complete mirror-symmetric geometry for all 110 Controls', () => {
    const value = pack(110, 40, 156)
    expect(value.points).toHaveLength(110)
    symmetric(value.points)
    complete(value.points)
  })
  it('puts every outer-row center on one circle without outliers', () => {
    const value = pack(110, 40, 156)
    const outer = rows(value.points).at(-1)!
    expect(outer.length).toBeGreaterThan(10)
    for (const point of outer) expect(Math.hypot(point.x, point.y)).toBeCloseTo(value.outer, 6)
    for (const point of value.points) expect(point.orbit).toBeLessThanOrEqual(value.outer + .000001)
  })
  it('spaces the entire exterior semicircle evenly without a missing edge seat', () => {
    const outer = rows(pack(110, 40, 156).points).at(-1)!
    const step = Math.PI / (outer.length - 1)
    for (let i = 1; i < outer.length; i++) expect(outer[i - 1]!.angle - outer[i]!.angle).toBeCloseTo(step, 8)
    expect(outer[0]!.angle).toBe(Math.PI)
    expect(outer.at(-1)!.angle).toBe(0)
  })
  it('fully occupies every inner row without sampling interior positions', () => {
    const points = pack(110, 40, 156).points
    expect(rows(points).length).toBeGreaterThan(1)
    complete(points)
  })
  it('keeps radial spacing uniform rather than attaching an isolated outer ring', () => {
    const grouped = rows(pack(110, 40, 156).points)
    const step = grouped[1]![0]!.orbit - grouped[0]![0]!.orbit
    expect(step).toBeGreaterThanOrEqual(92 - .000001)
    for (let i = 1; i < grouped.length; i++)
      expect(grouped[i]![0]!.orbit - grouped[i - 1]![0]!.orbit).toBeCloseTo(step, 6)
  })
  it('is symmetric for odd as well as even counts without fake Controls', () => {
    for (const count of [3, 7, 15, 21, 37, 109, 111, 321]) {
      const value = pack(count, 40, 156)
      expect(value.points).toHaveLength(count)
      expect(new Set(value.points.map(key)).size).toBe(count)
      symmetric(value.points)
      complete(value.points)
    }
  })
  it('preserves exact counts and valid geometry through row-capacity transitions', () => {
    for (let count = 2; count <= 180; count++) {
      const value = pack(count, 40, 156)
      expect(value.points).toHaveLength(count)
      expect(value.points.every(p => Number.isFinite(p.x) && Number.isFinite(p.y))).toBe(true)
      symmetric(value.points)
      complete(value.points)
    }
  })
  it('prevents collisions within and between complete rows at realistic counts', () => {
    for (const count of [2, 7, 14, 16, 22, 38, 110, 111, 320, 500])
      collisionFree(pack(count, 40, 156).points)
  })
  it('retains an intentional hub clearance without arbitrary interior holes', () => {
    const value = pack(110, 40, 156)
    expect(Math.min(...value.points.map(p => p.orbit))).toBeCloseTo(156, 6)
    for (const point of value.points) expect(point.orbit - 40 - 96).toBeGreaterThanOrEqual(20 - .000001)
    complete(value.points)
  })
  it('keeps empty and single-Control layouts finite and centered', () => {
    expect(pack(0, 40, 156)).toEqual({ points: [], outer: 156 })
    expect(pack(1, 40, 156)).toEqual({
      points: [{ x: 0, y: -156, orbit: 156, angle: Math.PI / 2 }], outer: 156,
    })
  })
  it('preserves symmetry at different bubble radii and hub clearances', () => {
    for (const radius of [20, 40, 84]) {
      const value = pack(38, radius, 96 + radius + 20)
      symmetric(value.points)
      complete(value.points)
      collisionFree(value.points, radius * 2 + 12)
    }
  })
  it('produces identical coordinates when called again', () => {
    expect(pack(110, 40, 156)).toEqual(pack(110, 40, 156))
  })
  it('retains every authorized Control exactly once without changing canonical data', () => {
    const p = halfBubbleAcceptanceProjection()
    const before = JSON.stringify(p)
    const value = build(p, all)
    const controls = value.nodes.filter(n => n.kind === 'control')
    expect(controls.map(n => n.assessmentNodeId).sort()).toEqual(p.controls.map(c => c.assessmentFrameworkNodeId).sort())
    expect(new Set(controls.map(n => n.radius))).toEqual(new Set([40]))
    expect(JSON.stringify(p)).toBe(before)
  })
  it('applies the same complete-row geometry to focused and filtered Domains', () => {
    const p = halfBubbleAcceptanceProjection()
    for (const focus of [
      { ...all, familyId: 'acceptance-family-0' },
      { ...all, familyIds: ['acceptance-family-12'] },
      { ...all, familyIds: ['acceptance-family-0', 'acceptance-family-12'] },
    ]) {
      const value = build(p, focus)
      const actual = value.nodes.filter(n => n.kind === 'control').map(n => {
        const x = n.x - value.center.x
        const y = n.y - value.center.y
        return { x, y, orbit: Math.hypot(x, y), angle: Math.atan2(-y, x) }
      })
      symmetric(actual)
      // Coordinate translation can round an endpoint by less than 1e-12.
      for (const row of rows(actual)) expect(row[0]!.x).toBeCloseTo(-row.at(-1)!.x, 6)
      expect(value.nodes.some(n => n.contextual)).toBe(false)
    }
  })
  it('keeps Domain brackets on a common exterior radius with a clearance band', () => {
    const value = build(halfBubbleAcceptanceProjection(), all)
    const controls = value.nodes.filter(n => n.kind === 'control')
    const outer = Math.max(...controls.map(n => Math.hypot(n.x - value.center.x, n.y - value.center.y)))
    for (const arc of value.arcs) expect(arc.radius).toBeCloseTo(outer + 40 + 24, 6)
  })
  it('does not move seats when status or source collection ordering changes', () => {
    const p = halfBubbleAcceptanceProjection()
    expect(build({ ...p, controls: [...p.controls].reverse().map(c => ({ ...c, status: 'not-started' as const })),
      families: [...p.families].reverse() }, all)).toEqual(build(p, all))
  })
})
