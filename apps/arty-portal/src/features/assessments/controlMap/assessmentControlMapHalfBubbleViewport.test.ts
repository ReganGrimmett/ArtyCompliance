import { describe, expect, it } from 'vitest'
import {
  compareHalfBubbleControlCodes, halfBubbleFittedViewport, halfBubbleReadingOrder,
} from './assessmentControlMapHalfBubbleViewport'

const layout = { width: 1600, height: 930 }
const code = (value: string, sortOrder = 0) => ({
  shortCode: value, code: `D.${value}`, sortOrder, assessmentFrameworkNodeId: `node-${value}`,
})

describe('Half Bubble fitted viewport and sequential identifiers', () => {
  it('fits both extents at default map zoom without a readable-floor overflow', () => {
    const v = halfBubbleFittedViewport(layout, { width: 910, height: 440 }, 100)
    expect(v.width).toBeLessThanOrEqual(910)
    expect(v.height).toBeLessThanOrEqual(440)
    expect(v.scale).toBeGreaterThan(0)
  })
  it('preserves the diagram aspect ratio and does not distort circles', () => {
    const v = halfBubbleFittedViewport(layout, { width: 1040, height: 512 }, 100)
    expect(v.width / v.height).toBeCloseTo(layout.width / layout.height, 8)
  })
  it('keeps the full extent at fractional viewport dimensions', () => {
    const v = halfBubbleFittedViewport(layout, { width: 893.5, height: 433.25 }, 100)
    expect(v.width).toBeLessThan(893.5)
    expect(v.height).toBeLessThan(433.25)
  })
  it('allows deliberate map zoom above the fitted baseline', () => {
    const base = halfBubbleFittedViewport(layout, { width: 900, height: 440 }, 100)
    const zoomed = halfBubbleFittedViewport(layout, { width: 900, height: 440 }, 120)
    expect(zoomed.scale / base.scale).toBeCloseTo(1.2)
  })
  it('restores Fit to the full extent regardless of the requested zoom', () => {
    expect(halfBubbleFittedViewport(layout, { width: 900, height: 440 }, 160, true))
      .toEqual(halfBubbleFittedViewport(layout, { width: 900, height: 440 }, 100))
  })
  it('returns finite dimensions during zero-sized or invalid initial measurements', () => {
    for (const value of [0, -1, NaN, Infinity]) {
      const v = halfBubbleFittedViewport({ width: value, height: value }, { width: value, height: value }, value)
      expect([v.scale, v.width, v.height].every(n => Number.isFinite(n) && n > 0)).toBe(true)
    }
  })
  it('sorts dotted identifiers numerically instead of lexicographically', () => {
    expect(['3.1.10', '3.1.2', '3.1.11', '3.1.1'].map(value => code(value))
      .sort(compareHalfBubbleControlCodes).map(item => item.shortCode))
      .toEqual(['3.1.1', '3.1.2', '3.1.10', '3.1.11'])
  })
  it('keeps display sequence numeric even when imported sortOrder values are scrambled', () => {
    expect([code('3.1.2', 0), code('3.1.1', 90), code('3.1.10', 1)]
      .sort(compareHalfBubbleControlCodes).map(item => item.shortCode))
      .toEqual(['3.1.1', '3.1.2', '3.1.10'])
  })
  it('supports alphanumeric non-CMMC identifiers and stable identity tie breaks', () => {
    expect(['AC-10', 'AC-2', 'AC-1'].map(value => code(value))
      .sort(compareHalfBubbleControlCodes).map(item => item.shortCode)).toEqual(['AC-1', 'AC-2', 'AC-10'])
    const a = { ...code('AC-1'), assessmentFrameworkNodeId: 'a' }
    const b = { ...a, assessmentFrameworkNodeId: 'b' }
    expect(compareHalfBubbleControlCodes(a, b)).toBeLessThan(0)
  })
  it('reads left to right across each horizontal row then moves down', () => {
    const values = [{ x: 0, y: 90 }, { x: 180, y: 10 }, { x: 90, y: 10 }]
    expect([...values].sort(halfBubbleReadingOrder)).toEqual([values[2], values[1], values[0]])
  })
})
