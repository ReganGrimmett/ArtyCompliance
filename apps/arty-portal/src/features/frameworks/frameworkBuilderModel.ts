import type {
  FrameworkNodeInput,
  FrameworkScoringProfileInput,
  FrameworkScoringRuleInput,
  FrameworkVersionDetail,
  ReplaceFrameworkVersionRequest,
} from '../../services/api/frameworks'

export const frameworkNodeTypes = [
  'Domain',
  'Family',
  'Control',
  'Requirement',
  'Objective',
  'SubObjective',
] as const

export const scoringMethods = [
  'None',
  'Additive',
] as const

export type FrameworkDraft =
  ReplaceFrameworkVersionRequest

export function emptyScoringProfile():
  FrameworkScoringProfileInput {
  return {
    name: 'Standard scoring',
    method: 'None',
    presetKey: null,
    initialScore: 0,
    allowNegativeScores: false,
    minimumScore: null,
    maximumScore: null,
    rules: [],
  }
}

export function versionToDraft(
  version: FrameworkVersionDetail,
): FrameworkDraft {
  const nodeById =
    new Map(
      version.nodes.map(
        node => [node.id, node],
      ),
    )

  const rulesByNodeId =
    new Map(
      version.scoringProfile?.rules.map(
        rule => [
          rule.frameworkNodeId,
          rule,
        ],
      ) ?? [],
    )

  const nodes: FrameworkNodeInput[] =
    version.nodes
      .slice()
      .sort(
        (a, b) =>
          a.sortOrder - b.sortOrder ||
          a.code.localeCompare(b.code),
      )
      .map(node => ({
        key: node.key,
        parentKey:
          node.parentNodeId
            ? nodeById.get(
                node.parentNodeId,
              )?.key ?? null
            : null,
        canonicalType:
          node.canonicalType,
        displayType:
          node.displayType,
        code:
          node.code,
        title:
          node.title,
        description:
          node.description,
        guidance:
          node.guidance,
        sortOrder:
          node.sortOrder,
        isAssessable:
          node.isAssessable,
        isScoreBearing:
          node.isScoreBearing,
        inheritanceAllowed:
          node.inheritanceAllowed,
        isSupplemental:
          node.isSupplemental,
        logicalNodeId:
          node.logicalNodeId,
        allowNotApplicable:
          node.allowNotApplicable,
        rollupFromChildren:
          node.rollupFromChildren,
      }))

  const scoringProfile:
    FrameworkScoringProfileInput =
    version.scoringProfile
      ? {
          name:
            version.scoringProfile.name,
          method:
            version.scoringProfile.method,
          presetKey:
            version.scoringProfile.presetKey,
          initialScore:
            version.scoringProfile.initialScore,
          allowNegativeScores:
            version.scoringProfile
              .allowNegativeScores,
          minimumScore:
            version.scoringProfile.minimumScore,
          maximumScore:
            version.scoringProfile.maximumScore,
          rules:
            nodes
              .filter(
                node =>
                  node.isScoreBearing,
              )
              .map(node => {
                const sourceNode =
                  version.nodes.find(
                    candidate =>
                      candidate.key ===
                      node.key,
                  )

                const rule =
                  sourceNode
                    ? rulesByNodeId.get(
                        sourceNode.id,
                      )
                    : undefined

                return {
                  nodeKey:
                    node.key,
                  metDelta:
                    rule?.metDelta ?? 0,
                  notMetDelta:
                    rule?.notMetDelta ?? 0,
                  needsEvidenceDelta:
                    rule?.needsEvidenceDelta ?? 0,
                  notApplicableDelta:
                    rule?.notApplicableDelta ?? 0,
                  isRequiredForCompletion:
                    rule
                      ?.isRequiredForCompletion ??
                    true,
                }
              }),
        }
      : emptyScoringProfile()

  return {
    expectedConcurrencyToken:
      version.concurrencyToken,
    versionLabel:
      version.versionLabel,
    revision:
      version.revision,
    level:
      version.level,
    profile:
      version.profile,
    terminologyJson:
      version.terminologyJson,
    nodes,
    scoringProfile,
  }
}

export function createFrameworkNode(
  nodes: FrameworkNodeInput[],
  parentKey: string | null = null,
): FrameworkNodeInput {
  const nextOrder =
    nodes.length === 0
      ? 10
      : Math.max(
          ...nodes.map(
            node => node.sortOrder,
          ),
        ) + 10

  return {
    key: '',
    parentKey,
    canonicalType:
      parentKey
        ? 'Requirement'
        : 'Domain',
    displayType:
      parentKey
        ? 'Requirement'
        : 'Domain',
    code: '',
    title: '',
    description: null,
    guidance: null,
    sortOrder: nextOrder,
    isAssessable:
      parentKey !== null,
    isScoreBearing: false,
    inheritanceAllowed: false,
    isSupplemental: false,
    logicalNodeId: null,
    allowNotApplicable: false,
    rollupFromChildren:
      parentKey === null,
  }
}

export function reconcileScoringRules(
  nodes: FrameworkNodeInput[],
  existing: FrameworkScoringRuleInput[],
) {
  const byKey =
    new Map(
      existing.map(
        rule => [rule.nodeKey, rule],
      ),
    )

  return nodes
    .filter(node => node.isScoreBearing)
    .map(node => {
      const existingRule =
        byKey.get(node.key)

      return existingRule ?? {
        nodeKey: node.key,
        metDelta: 0,
        notMetDelta: 0,
        needsEvidenceDelta: 0,
        notApplicableDelta: 0,
        isRequiredForCompletion: true,
      }
    })
}

export function removeNode(
  nodes: FrameworkNodeInput[],
  key: string,
) {
  if (
    nodes.some(
      node =>
        node.parentKey === key,
    )
  ) {
    throw new Error(
      'Remove or re-parent child nodes before deleting this node.',
    )
  }

  return nodes.filter(
    node => node.key !== key,
  )
}

export function validateDraft(
  draft: FrameworkDraft,
) {
  const errors: string[] = []

  if (!draft.versionLabel.trim()) {
    errors.push(
      'Version label is required.',
    )
  }

  if (!draft.revision.trim()) {
    errors.push(
      'Revision is required.',
    )
  }

  if (draft.nodes.length === 0) {
    errors.push(
      'At least one framework node is required.',
    )
  }

  const normalizedKeys =
    draft.nodes.map(
      node => node.key.trim().toLowerCase(),
    )

  if (
    new Set(normalizedKeys).size !==
    normalizedKeys.length
  ) {
    errors.push(
      'Framework node keys must be unique.',
    )
  }

  const keys =
    new Set(
      draft.nodes.map(
        node => node.key.trim(),
      ),
    )

  for (const node of draft.nodes) {
    if (!node.key.trim()) {
      errors.push(
        'Every node requires a key.',
      )
    }

    if (!node.code.trim()) {
      errors.push(
        `Node ${node.key || '(new node)'} requires a code.`,
      )
    }

    if (!node.title.trim()) {
      errors.push(
        `Node ${node.key || '(new node)'} requires a title.`,
      )
    }

    if (
      node.parentKey &&
      !keys.has(node.parentKey)
    ) {
      errors.push(
        `Node ${node.key} references missing parent ${node.parentKey}.`,
      )
    }

    if (
      node.parentKey &&
      node.parentKey === node.key
    ) {
      errors.push(
        `Node ${node.key} cannot be its own parent.`,
      )
    }
  }

  if (
    draft.scoringProfile.method ===
      'Additive' &&
    draft.nodes.some(
      node =>
        node.isScoreBearing,
    ) &&
    draft.scoringProfile.rules.length ===
      0
  ) {
    errors.push(
      'Additive scoring requires scoring rules for score-bearing nodes.',
    )
  }

  return errors
}

export function isDraftStatus(
  status: string,
) {
  return status === 'Draft'
}