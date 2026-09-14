import { describe, expect, it } from 'vitest'
import { buildSwimlaneRowExtents, swimlaneRevealOffset, visibleSwimlaneRows } from './assessmentControlMapSwimlaneWindow'

describe('Swimlane bounded local scrolling and windowing', () => {
  it('creates contiguous row extents without overlapping rows', () => {
    expect(buildSwimlaneRowExtents([100, 120, 80])).toEqual([
      { index: 0, top: 0, bottom: 100, height: 100 }, { index: 1, top: 100, bottom: 220, height: 120 },
      { index: 2, top: 220, bottom: 300, height: 80 },
    ])
  })
  it('keeps typical 14-Family Frameworks fully mounted', () => {
    const rows = buildSwimlaneRowExtents(Array(14).fill(120))
    expect(visibleSwimlaneRows(rows, 300, 500, null)).toBe(rows)
  })
  it('windows a 1000-Family Framework with bounded overscan', () => {
    const rows = buildSwimlaneRowExtents(Array(1000).fill(120))
    const visible = visibleSwimlaneRows(rows, 60000, 600, null)
    expect(visible.length).toBeLessThan(20)
    expect(visible.some(row => row.index === 500)).toBe(true)
    expect(visible.some(row => row.index === 504)).toBe(true)
  })
  it('keeps the keyboard-focused row mounted outside the visible window', () => {
    const rows = buildSwimlaneRowExtents(Array(1000).fill(120))
    expect(visibleSwimlaneRows(rows, 0, 600, 999).some(row => row.index === 999)).toBe(true)
  })
  it('handles the last row without inventing out-of-range entries', () => {
    const rows = buildSwimlaneRowExtents(Array(120).fill(120))
    const visible = visibleSwimlaneRows(rows, 14000, 600, null)
    expect(visible.at(-1)!.index).toBe(119)
    expect(visible.every(row => row.index >= 0 && row.index < 120)).toBe(true)
  })
  it('rejects invalid row heights', () => {
    for (const value of [0, -1, NaN, Infinity]) expect(() => buildSwimlaneRowExtents([value])).toThrow()
  })
  it('does not scroll an already visible target', () => {
    expect(swimlaneRevealOffset(100, 400, 200, 40)).toBe(100)
  })
  it('reveals an offscreen target with the minimum displacement', () => {
    expect(swimlaneRevealOffset(100, 400, 600, 40)).toBe(240)
    expect(swimlaneRevealOffset(100, 400, 20, 40)).toBe(20)
  })
  it('aligns oversized targets without oscillating', () => {
    expect(swimlaneRevealOffset(0, 100, 80, 200)).toBe(80)
    expect(swimlaneRevealOffset(80, 100, 80, 200)).toBe(80)
  })
  it('does not propagate invalid measurements to the scroll position', () => {
    expect(swimlaneRevealOffset(12, 0, 20, 40)).toBe(12)
    expect(swimlaneRevealOffset(12, 100, NaN, 40)).toBe(12)
  })
})
