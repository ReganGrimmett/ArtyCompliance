export type FrameworkHierarchyEntry<T> = {
  node: T
  depth: number
}

export function flattenHierarchy<T>(
  nodes: readonly T[],
  keyFor: (node: T) => string,
  parentKeyFor:
    (node: T) => string | null,
  sortOrderFor:
    (node: T) => number,
  codeFor:
    (node: T) => string,
): FrameworkHierarchyEntry<T>[] {
  const keys =
    new Set(
      nodes.map(
        node => keyFor(node),
      ),
    )

  const childrenByParent =
    new Map<string | null, T[]>()

  for (const node of nodes) {
    const key =
      keyFor(node)

    const requestedParent =
      parentKeyFor(node)

    const parent =
      requestedParent &&
      requestedParent !== key &&
      keys.has(requestedParent)
        ? requestedParent
        : null

    const children =
      childrenByParent.get(parent) ??
      []

    children.push(node)

    childrenByParent.set(
      parent,
      children,
    )
  }

  const compare =
    (left: T, right: T) =>
      sortOrderFor(left) -
        sortOrderFor(right) ||
      codeFor(left).localeCompare(
        codeFor(right),
        undefined,
        {
          numeric: true,
          sensitivity: 'base',
        },
      ) ||
      keyFor(left).localeCompare(
        keyFor(right),
      )

  for (
    const children
    of childrenByParent.values()
  ) {
    children.sort(compare)
  }

  const result:
    FrameworkHierarchyEntry<T>[] =
      []

  const visited =
    new Set<string>()

  function visit(
    node: T,
    depth: number,
  ) {
    const key =
      keyFor(node)

    if (visited.has(key)) {
      return
    }

    visited.add(key)

    result.push({
      node,
      depth,
    })

    for (
      const child
      of childrenByParent.get(key) ??
        []
    ) {
      visit(
        child,
        depth + 1,
      )
    }
  }

  for (
    const root
    of childrenByParent.get(null) ??
      []
  ) {
    visit(root, 0)
  }

  // Preserve malformed historical data instead of hiding it.
  for (
    const node
    of [...nodes].sort(compare)
  ) {
    if (
      !visited.has(
        keyFor(node),
      )
    ) {
      visit(node, 0)
    }
  }

  return result
}
