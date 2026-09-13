import type { HalfBubbleLabelLayout, HalfBubbleTextMeasure } from './assessmentControlMapHalfBubbleDetail'

export type HalfBubbleUniformSeat = {
  x: number
  y: number
  angle: number
  orbit: number
}

/** Within a Domain: outer semicircular row left to right, then the next row inward. */
export function compareHalfBubbleRingSeats(
  a: Pick<HalfBubbleUniformSeat, 'orbit' | 'angle' | 'x'>,
  b: Pick<HalfBubbleUniformSeat, 'orbit' | 'angle' | 'x'>,
) {
  return Math.abs(a.orbit - b.orbit) > .000001
    ? b.orbit - a.orbit : b.angle - a.angle || a.x - b.x
}

/**
 * Allocate exact, fully occupied concentric semicircular rows.
 *
 * A row is never truncated or sampled. Its n seats use theta = pi * j/(n-1),
 * so every seat has a reflected partner and both row ends share the baseline.
 * Adjacent row radii and adjacent-seat chord distances are at least one pitch.
 * The control count, not labels, status, Domain sizes or viewport, determines
 * geometry. No placeholder seats or duplicate controls are introduced.
 */
export function packUniformHalfBubbleSeats(
  count: number,
  radius: number,
  minimumOrbit: number,
): { points: HalfBubbleUniformSeat[]; outer: number } {
  if (!Number.isSafeInteger(count) || count < 0 ||
      !Number.isFinite(radius) || radius <= 0 ||
      !Number.isFinite(minimumOrbit) || minimumOrbit < 0) {
    throw new Error('Invalid Half Bubble geometry inputs.')
  }
  if (count === 0) return { points: [], outer: minimumOrbit }
  const pitch = radius * 2 + 12
  if (count === 1) {
    const orbit = Math.max(minimumOrbit, pitch)
    return { points: [{ x: 0, y: -orbit, angle: Math.PI / 2, orbit }], outer: orbit }
  }
  const inner = Math.max(minimumOrbit, pitch / 2)
  const capacity = (orbit: number) =>
    1 + Math.floor(Math.PI / (2 * Math.asin(Math.min(1, pitch / (2 * orbit)))) + 1e-10)
  const chord = (orbit: number, seats: number) =>
    2 * orbit * Math.sin(Math.PI / (2 * (seats - 1)))

  // A one-row layout is the initial feasible bound. Search only row counts
  // whose minimum outer radius can improve it; no framework-specific quotas.
  const oneRow = Math.max(inner, pitch / (2 * Math.sin(Math.PI / (2 * (count - 1)))))
  let rings = [oneRow]
  let outer = oneRow
  for (let rows = 2; rows <= Math.floor(count / 2); rows++) {
    if (inner + (rows - 1) * pitch >= outer - .000001) break
    const totalCapacity = (step: number) => {
      let total = 0
      for (let row = 0; row < rows; row++) total += capacity(inner + row * step)
      return total
    }
    let low = pitch
    let high = Math.max(pitch, (oneRow - inner) / (rows - 1))
    while (totalCapacity(high) < count) high *= 2
    for (let iteration = 0; iteration < 56; iteration++) {
      const middle = (low + high) / 2
      if (totalCapacity(middle) >= count) high = middle
      else low = middle
    }
    // Keep round-off away from an exact chord-capacity threshold.
    const step = high * (1 + 1e-10)
    const candidateOuter = inner + (rows - 1) * step
    if (candidateOuter < outer) {
      outer = candidateOuter
      rings = Array.from({ length: rows }, (_, row) => inner + row * step)
    }
  }

  const counts = rings.map(capacity)
  let remaining = counts.reduce((sum, value) => sum + value, 0) - count
  const targetChord = Math.PI * rings.reduce((sum, value) => sum + value, 0) / (count - rings.length)
  while (remaining > 0) {
    // Redistribute spacing across a complete row instead of deleting a point
    // from one side. Choose the smallest change in inter-bubble spacing error.
    let best = -1
    let bestCost = Number.POSITIVE_INFINITY
    for (let row = 0; row < rings.length; row++) {
      const seats = counts[row]!
      if (seats <= 2) continue
      const orbit = rings[row]!
      const cost = (chord(orbit, seats - 1) - targetChord) ** 2 -
        (chord(orbit, seats) - targetChord) ** 2
      if (cost < bestCost) { best = row; bestCost = cost }
    }
    if (best < 0) throw new Error('Unable to allocate complete Half Bubble rows.')
    counts[best] = counts[best]! - 1
    remaining--
  }

  const points: HalfBubbleUniformSeat[] = []
  for (let row = 0; row < rings.length; row++) {
    const orbit = rings[row]!
    const seats = counts[row]!
    for (let index = 0; index < seats; index++) {
      const angle = Math.PI * (1 - index / (seats - 1))
      // Exact baseline endpoints and apex remove floating-point asymmetry.
      const x = index === 0 ? -orbit : index === seats - 1 ? orbit :
        index * 2 === seats - 1 ? 0 : Math.cos(angle) * orbit
      const y = index === 0 || index === seats - 1 ? 0 : -Math.sin(angle) * orbit
      points.push({ x, y, angle, orbit })
    }
  }
  // Contiguous angular slices retain the current Domain grouping contract.
  points.sort((a, b) => b.angle - a.angle || a.orbit - b.orbit || a.x - b.x)
  return { points, outer }
}

/**
 * A Control identifier is indivisible. Fit the complete string to one baseline
 * without changing the circle radius, inserting line breaks or dropping digits.
 * Hubs continue to use the existing multiline label function.
 */
export function layoutHalfBubbleControlLabel(
  code: string,
  radius: number,
  preferredSize = 26,
  measure: HalfBubbleTextMeasure = (text, size) => Array.from(text).reduce((width, character) =>
    width + (/^[ilI1.,:;| ]$/.test(character) ? .36 : /^[MW@#]$/.test(character) ? .95 : .68) * size, 0),
): HalfBubbleLabelLayout {
  const safeRadius = Math.max(1, Number.isFinite(radius) ? radius - 6 : 1)
  const preferred = Math.max(1, Number.isFinite(preferredSize) ? preferredSize : 26)
  const measured = measure(code, preferred)
  const width = Number.isFinite(measured) && measured >= 0
    ? measured : Math.max(1, Array.from(code).length) * preferred
  // Leave vertical clearance for ascenders/descenders as well as horizontal fit.
  const factor = Math.min(1, safeRadius / Math.max(1, Math.hypot(width / 2, preferred * .62)))
  const fontSize = preferred * factor
  return { lines: [code], fontSize, lineHeight: fontSize }
}
