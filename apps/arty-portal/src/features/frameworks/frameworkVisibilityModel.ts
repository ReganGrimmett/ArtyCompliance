import type {
  FrameworkHierarchyEntry,
} from './frameworkHierarchyModel'

export function visibleHierarchyEntries<T>(
  entries:
    readonly FrameworkHierarchyEntry<T>[],
  expandedKeys:
    ReadonlySet<string>,
  keyFor:
    (node: T) => string,
): FrameworkHierarchyEntry<T>[] {
  const visible:
    FrameworkHierarchyEntry<T>[] =
      []

  const ancestorKeys:
    string[] = []

  for (const entry of entries) {
    ancestorKeys.length =
      entry.depth

    let isVisible =
      entry.depth === 0

    if (entry.depth > 0) {
      isVisible = true

      for (
        let depth = 0;
        depth < entry.depth;
        depth += 1
      ) {
        const ancestorKey =
          ancestorKeys[depth]

        if (
          !ancestorKey ||
          !expandedKeys.has(
            ancestorKey,
          )
        ) {
          isVisible = false
          break
        }
      }
    }

    if (isVisible) {
      visible.push(entry)
    }

    ancestorKeys[entry.depth] =
      keyFor(entry.node)
  }

  return visible
}
