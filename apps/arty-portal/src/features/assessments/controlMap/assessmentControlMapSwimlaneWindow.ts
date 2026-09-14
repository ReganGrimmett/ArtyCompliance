export type SwimlaneRowExtent = { index: number; top: number; height: number; bottom: number }

/** Shared by scrolling and windowing. All dimensions are local to the lane viewport. */
export function buildSwimlaneRowExtents(heights: readonly number[]): readonly SwimlaneRowExtent[] {
  let top = 0
  return heights.map((height, index) => {
    if (!Number.isFinite(height) || height <= 0) throw new Error('Invalid Swimlane row height.')
    const row = { index, top, height, bottom: top + height }
    top = row.bottom
    return row
  })
}

/** Keep small Frameworks fully mounted. Large lists retain overscan and the currently focused row. */
export function visibleSwimlaneRows(
  rows: readonly SwimlaneRowExtent[], scrollTop: number, viewportHeight: number, activeIndex: number | null,
): readonly SwimlaneRowExtent[] {
  if (rows.length <= 80) return rows
  const top = Number.isFinite(scrollTop) ? Math.max(0, scrollTop) : 0
  const bottom = top + (Number.isFinite(viewportHeight) ? Math.max(1, viewportHeight) : 1)
  let lo = 0
  let hi = rows.length
  while (lo < hi) {
    const mid = Math.floor((lo + hi) / 2)
    if (rows[mid]!.bottom <= top) lo = mid + 1
    else hi = mid
  }
  const first = Math.max(0, Math.min(rows.length - 1, lo) - 4)
  let last = Math.min(rows.length, lo + 1)
  while (last < rows.length && rows[last]!.top < bottom) last++
  last = Math.min(rows.length, last + 4)
  const indices = new Set<number>()
  for (let index = first; index < last; index++) indices.add(index)
  if (activeIndex !== null && Number.isInteger(activeIndex) && activeIndex >= 0 && activeIndex < rows.length) {
    indices.add(activeIndex)
  }
  return [...indices].sort((a, b) => a - b).map(index => rows[index]!)
}

/** Returns only the displacement needed to expose a target; never scrolls the page or modal. */
export function swimlaneRevealOffset(
  scroll: number, viewport: number, start: number, length: number,
) {
  if (![scroll, viewport, start, length].every(Number.isFinite) || viewport <= 0 || length < 0) return scroll
  if (start < scroll) return Math.max(0, start)
  if (start + length > scroll + viewport) return Math.max(0, start + Math.min(length, viewport) - viewport)
  return scroll
}
