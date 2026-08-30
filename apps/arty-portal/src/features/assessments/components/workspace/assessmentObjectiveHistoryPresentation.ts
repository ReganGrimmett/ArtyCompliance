import type {
  AssessmentObjectiveAggregateHistoryItem,
} from '../../../../services/api/assessmentObjectiveConnected'

export type AssessmentObjectiveHistoryChangeRow = {
  field: string
  previous: string
  next: string
}

const actionLabels:
  Record<string, string> = {
    PreparationStatusesUpdated:
      'Preparation Status updated',

    TrendingDeterminationUpdated:
      'Trending Determination updated',

    C3PaoEvidenceStatusesUpdated:
      'C3PAO Evidence Status updated',

    FinalDeterminationUpdated:
      'Final Determination updated',

    ImplementationStatementUpdated:
      'Implementation Statement updated',

    SummaryNotesUpdated:
      'Summary Notes updated',

    C3PaoAssessmentNotesUpdated:
      'C3PAO Assessment Notes updated',
  }

const domainValueLabels:
  Record<string, string> = {
    NotSet:
      'Not Set',

    NotMet:
      'Not Met',

    NotApplicable:
      'Not Applicable',

    NeedsDocumentation:
      'Needs Documentation',

    NeedsTechnicalUpdate:
      'Needs Technical Update',

    NeedsArtifact:
      'Needs Artifact',

    NeedMoreInformation:
      'Need More Information',

    DirectMember:
      'Direct Member',

    ProviderDelegated:
      'Provider Delegated',

    ExternalGrant:
      'External Grant',
  }

const fieldLabels:
  Record<string, string> = {
    preparationstatuses:
      'Preparation Status',

    trendingdetermination:
      'Trending Determination',

    implementationstatement:
      'Implementation Statement',

    summarynotes:
      'Summary Notes',

    c3paoevidencestatuses:
      'C3PAO Evidence Status',

    finaldetermination:
      'Final Determination',

    c3paoassessmentnotes:
      'C3PAO Assessment Notes',

    status:
      'Status',

    priority:
      'Priority',

    owneruserid:
      'Owner',

    ownerresourceroledefinitionid:
      'Owner Role',

    dueatutc:
      'Due Date',

    targetcompletiondateutc:
      'Target Completion Date',

    actualcompletiondateutc:
      'Actual Completion Date',

    lifecyclestate:
      'Lifecycle State',

    workflowstate:
      'Workflow State',
  }

const ignoredFields =
  new Set([
    'id',
    'assessmentid',
    'assessmentframeworknodeid',
    'logicalnodeid',
    'concurrencytoken',
    'updatedatutc',
    'updatedbyuserid',
    'createdatutc',
    'createdbyuserid',
    'versionnumber',
  ])

function normalizedFieldKey(
  value: string,
) {
  return value
    .replace(
      /[^A-Za-z0-9]/g,
      '',
    )
    .toLowerCase()
}

function isRecord(
  value: unknown,
): value is Record<
  string,
  unknown
> {
  return (
    value !== null &&
    typeof value ===
      'object' &&
    !Array.isArray(
      value,
    )
  )
}

function parseHistoryJson(
  value:
    string | null,
): unknown {
  if (!value) {
    return null
  }

  try {
    return JSON.parse(
      value,
    ) as unknown
  } catch {
    return value
  }
}

function compactText(
  value: string,
  maximum = 320,
) {
  const normalized =
    value
      .replace(
        /<[^>]*>/g,
        ' ',
      )
      .replace(
        /\s+/g,
        ' ',
      )
      .trim()

  if (
    normalized.length <=
    maximum
  ) {
    return normalized
  }

  return `${normalized.slice(
    0,
    maximum - 1,
  )}…`
}

function comparable(
  value: unknown,
) {
  try {
    return JSON.stringify(
      value,
    )
  } catch {
    return String(
      value,
    )
  }
}

export function objectiveHistoryLabelToken(
  value: string,
) {
  const trimmed =
    value.trim()

  if (!trimmed) {
    return '—'
  }

  if (
    domainValueLabels[
      trimmed
    ]
  ) {
    return domainValueLabels[
      trimmed
    ]
  }

  return trimmed
    .replace(
      /[_-]+/g,
      ' ',
    )
    .replace(
      /([a-z0-9])([A-Z])/g,
      '$1 $2',
    )
    .replace(
      /\s+/g,
      ' ',
    )
    .trim()
}

export function objectiveHistoryActionLabel(
  action: string,
) {
  return (
    actionLabels[
      action
    ] ??
    objectiveHistoryLabelToken(
      action,
    )
  )
}

export function objectiveHistoryFieldLabel(
  field: string,
) {
  const normalized =
    normalizedFieldKey(
      field,
    )

  return (
    fieldLabels[
      normalized
    ] ??
    objectiveHistoryLabelToken(
      field,
    )
  )
}

export function objectiveHistoryValueLabel(
  value: unknown,
): string {
  if (
    value === null ||
    value === undefined
  ) {
    return '—'
  }

  if (
    typeof value ===
      'boolean'
  ) {
    return value
      ? 'Yes'
      : 'No'
  }

  if (
    typeof value ===
      'number'
  ) {
    return String(
      value,
    )
  }

  if (
    typeof value ===
      'string'
  ) {
    const trimmed =
      value.trim()

    if (!trimmed) {
      return '—'
    }

    if (
      /^[A-Za-z][A-Za-z0-9_-]*$/.test(
        trimmed,
      )
    ) {
      return objectiveHistoryLabelToken(
        trimmed,
      )
    }

    return compactText(
      trimmed,
    )
  }

  if (
    Array.isArray(
      value,
    )
  ) {
    if (
      value.length ===
      0
    ) {
      return '—'
    }

    return compactText(
      value
        .map(
          item =>
            objectiveHistoryValueLabel(
              item,
            ),
        )
        .join(
          ', ',
        ),
    )
  }

  if (
    isRecord(
      value,
    )
  ) {
    const entries =
      Object.entries(
        value,
      )
        .filter(
          ([key]) =>
            !ignoredFields.has(
              normalizedFieldKey(
                key,
              ),
            ),
        )
        .slice(
          0,
          12,
        )

    if (
      entries.length ===
      0
    ) {
      return '—'
    }

    return compactText(
      entries
        .map(
          ([key, item]) =>
            `${objectiveHistoryFieldLabel(
              key,
            )}: ${objectiveHistoryValueLabel(
              item,
            )}`,
        )
        .join(
          ' · ',
        ),
      500,
    )
  }

  return compactText(
    String(
      value,
    ),
  )
}

function meaningfulObjectEntries(
  value:
    Record<string, unknown>,
) {
  return Object.entries(
    value,
  ).filter(
    ([key]) =>
      !ignoredFields.has(
        normalizedFieldKey(
          key,
        ),
      ),
  )
}

export function objectiveHistoryChangeRows(
  item:
    AssessmentObjectiveAggregateHistoryItem,
): AssessmentObjectiveHistoryChangeRow[] {
  const before =
    parseHistoryJson(
      item.beforeJson,
    )

  const after =
    parseHistoryJson(
      item.afterJson,
    )

  if (
    isRecord(
      before,
    ) &&
    isRecord(
      after,
    )
  ) {
    const keys =
      Array.from(
        new Set([
          ...Object.keys(
            before,
          ),
          ...Object.keys(
            after,
          ),
        ]),
      )

    return keys
      .filter(
        key =>
          !ignoredFields.has(
            normalizedFieldKey(
              key,
            ),
          ),
      )
      .filter(
        key =>
          comparable(
            before[
              key
            ],
          ) !==
          comparable(
            after[
              key
            ],
          ),
      )
      .slice(
        0,
        20,
      )
      .map(
        key => ({
          field:
            objectiveHistoryFieldLabel(
              key,
            ),

          previous:
            objectiveHistoryValueLabel(
              before[
                key
              ],
            ),

          next:
            objectiveHistoryValueLabel(
              after[
                key
              ],
            ),
        }),
      )
  }

  if (
    isRecord(
      before,
    ) ||
    isRecord(
      after,
    )
  ) {
    const beforeEntries =
      isRecord(
        before,
      )
        ? meaningfulObjectEntries(
            before,
          )
        : []

    const afterEntries =
      isRecord(
        after,
      )
        ? meaningfulObjectEntries(
            after,
          )
        : []

    const keys =
      Array.from(
        new Set([
          ...beforeEntries.map(
            ([key]) =>
              key,
          ),
          ...afterEntries.map(
            ([key]) =>
              key,
          ),
        ]),
      )

    return keys
      .slice(
        0,
        20,
      )
      .map(
        key => ({
          field:
            objectiveHistoryFieldLabel(
              key,
            ),

          previous:
            isRecord(
              before,
            )
              ? objectiveHistoryValueLabel(
                  before[
                    key
                  ],
                )
              : '—',

          next:
            isRecord(
              after,
            )
              ? objectiveHistoryValueLabel(
                  after[
                    key
                  ],
                )
              : '—',
        }),
      )
  }

  if (
    before !== null ||
    after !== null
  ) {
    return [
      {
        field:
          'Value',

        previous:
          objectiveHistoryValueLabel(
            before,
          ),

        next:
          objectiveHistoryValueLabel(
            after,
          ),
      },
    ]
  }

  return []
}

export function objectiveHistoryActorLabel(
  item:
    AssessmentObjectiveAggregateHistoryItem,
) {
  if (
    item.actorDisplayName
      ?.trim()
  ) {
    return item
      .actorDisplayName
      .trim()
  }

  if (
    item.actorUserId
  ) {
    return 'Unknown user'
  }

  return 'System / service'
}

export function objectiveHistoryOrganizationLabel(
  name:
    string | null,
  id:
    string | null,
) {
  if (
    name?.trim()
  ) {
    return name.trim()
  }

  if (id) {
    return 'Unknown organization'
  }

  return '—'
}

export function objectiveHistoryDetailLabel(
  detailJson:
    string | null,
) {
  return objectiveHistoryValueLabel(
    parseHistoryJson(
      detailJson,
    ),
  )
}

export function objectiveHistoryRawPayload(
  item:
    AssessmentObjectiveAggregateHistoryItem,
) {
  return JSON.stringify(
    {
      entityType:
        item.entityType,

      entityId:
        item.entityId,

      actorUserId:
        item.actorUserId,

      actorOrganizationId:
        item.actorOrganizationId,

      targetOrganizationId:
        item.targetOrganizationId,

      accessPath:
        item.accessPath,

      designation:
        item.designation,

      accessGrantId:
        item.accessGrantId,

      before:
        parseHistoryJson(
          item.beforeJson,
        ),

      after:
        parseHistoryJson(
          item.afterJson,
        ),

      detail:
        parseHistoryJson(
          item.detailJson,
        ),
    },
    null,
    2,
  )
}