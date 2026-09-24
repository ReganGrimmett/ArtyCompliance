import {
  complianceInventoryAreaDefinition,
  defaultComplianceInventoryQueryState,
  parseComplianceInventoryQueryState,
  serializeComplianceInventoryQueryState,
  type ComplianceInventoryArea,
} from './complianceOperationsInventoryWorkspaceModel'

import type {
  ComplianceOperationsPermission,
} from '../security/complianceOperationsPermissions'

export type ComplianceInventoryDetailArea =
  Exclude<
    ComplianceInventoryArea,
    'overview'
  >

export type ComplianceInventoryDetailTab = Readonly<{
  key: string
  label: string
  responseKey: string | null
}>

export type ComplianceInventoryDetailDefinition = Readonly<{
  area: ComplianceInventoryDetailArea
  label: string
  endpoint: string
  permission: ComplianceOperationsPermission
  recordIdField:
    | 'id'
    | 'assignmentId'
    | 'profileId'
    | 'productId'
  tabs: readonly ComplianceInventoryDetailTab[]
}>

const tab = (
  key: string,
  label: string,
  responseKey: string | null,
): ComplianceInventoryDetailTab => ({
  key,
  label,
  responseKey,
})

const definitions:
  readonly ComplianceInventoryDetailDefinition[] = [
    {
      area:
        'users',
      label:
        'User',
      endpoint:
        'users',
      permission:
        complianceInventoryAreaDefinition(
          'users',
        ).permission,
      recordIdField:
        'id',
      tabs: [
        tab(
          'overview',
          'Overview',
          'overview',
        ),
        tab(
          'identity',
          'Identity',
          'identity',
        ),
        tab(
          'licenses',
          'Licenses',
          'licenses',
        ),
        tab(
          'groups',
          'Groups',
          'groups',
        ),
        tab(
          'privileged-access',
          'Privileged Access',
          'privilegedAccess',
        ),
        tab(
          'devices',
          'Devices',
          'devices',
        ),
        tab(
          'sharepoint-access',
          'SharePoint Access',
          'sharePointAccess',
        ),
        tab(
          'sign-in-activity',
          'Sign-In Activity',
          'signInActivity',
        ),
        tab(
          'changes',
          'Changes',
          'changes',
        ),
        tab(
          'reviews',
          'Reviews',
          'reviews',
        ),
        tab(
          'linked-work',
          'Linked Work',
          'linkedWork',
        ),
        tab(
          'source-details',
          'Source Details',
          'sourceDetails',
        ),
        tab(
          'history',
          'History',
          'history',
        ),
      ],
    },
    {
      area:
        'devices',
      label:
        'Device',
      endpoint:
        'devices',
      permission:
        complianceInventoryAreaDefinition(
          'devices',
        ).permission,
      recordIdField:
        'id',
      tabs: [
        tab(
          'overview',
          'Overview',
          'overview',
        ),
        tab(
          'identity-hardware',
          'Identity & Hardware',
          'identityAndHardware',
        ),
        tab(
          'source-coverage',
          'Source Coverage',
          'sourceCoverage',
        ),
        tab(
          'intune',
          'Intune',
          'sourceDetails',
        ),
        tab(
          'defender',
          'Defender',
          'sourceDetails',
        ),
        tab(
          'entra',
          'Entra',
          'sourceDetails',
        ),
        tab(
          'azure',
          'Azure',
          'sourceDetails',
        ),
        tab(
          'software',
          'Software',
          'software',
        ),
        tab(
          'changes',
          'Changes',
          'changes',
        ),
        tab(
          'reviews',
          'Reviews',
          'reviews',
        ),
        tab(
          'linked-work',
          'Findings / Linked Work',
          'linkedWork',
        ),
        tab(
          'history',
          'History',
          'history',
        ),
      ],
    },
    {
      area:
        'groups',
      label:
        'Group',
      endpoint:
        'groups',
      permission:
        complianceInventoryAreaDefinition(
          'groups',
        ).permission,
      recordIdField:
        'id',
      tabs: [
        tab(
          'overview',
          'Overview',
          'overview',
        ),
        tab(
          'members',
          'Members',
          'userMembers',
        ),
        tab(
          'owners',
          'Owners',
          'owners',
        ),
        tab(
          'privileged-assignments',
          'Privileged Assignments',
          'privilegedAssignments',
        ),
        tab(
          'sharepoint-access',
          'SharePoint Access',
          'sharePointAccess',
        ),
        tab(
          'changes',
          'Changes',
          'changes',
        ),
        tab(
          'reviews',
          'Reviews',
          'reviews',
        ),
        tab(
          'source-details',
          'Source Details',
          'sourceDetails',
        ),
      ],
    },
    {
      area:
        'privileged-access',
      label:
        'Privileged Access',
      endpoint:
        'privileged-access',
      permission:
        complianceInventoryAreaDefinition(
          'privileged-access',
        ).permission,
      recordIdField:
        'assignmentId',
      tabs: [
        tab(
          'overview',
          'Overview',
          'overview',
        ),
        tab(
          'user',
          'User',
          'user',
        ),
        tab(
          'group',
          'Group',
          'group',
        ),
        tab(
          'changes',
          'Changes',
          'changes',
        ),
        tab(
          'reviews',
          'Reviews',
          'reviews',
        ),
        tab(
          'linked-work',
          'Linked Work',
          'linkedWork',
        ),
        tab(
          'source-details',
          'Source Details',
          'sourceDetails',
        ),
      ],
    },
    {
      area:
        'service-accounts',
      label:
        'Service Account',
      endpoint:
        'service-accounts',
      permission:
        complianceInventoryAreaDefinition(
          'service-accounts',
        ).permission,
      recordIdField:
        'profileId',
      tabs: [
        tab(
          'overview',
          'Overview',
          null,
        ),
        tab(
          'microsoft-observed',
          'Microsoft Observed Data',
          null,
        ),
        tab(
          'arty-governance',
          'Arty Governance Data',
          null,
        ),
        tab(
          'privileged-access',
          'Privileged Access',
          'privilegedAccess',
        ),
        tab(
          'changes',
          'Changes',
          'changes',
        ),
        tab(
          'reviews',
          'Reviews',
          'reviews',
        ),
        tab(
          'linked-work',
          'Linked Work',
          'linkedWork',
        ),
        tab(
          'history',
          'History',
          'governanceHistory',
        ),
        tab(
          'source-details',
          'Source Details',
          'sourceDetails',
        ),
      ],
    },
    {
      area:
        'software',
      label:
        'Software',
      endpoint:
        'software',
      permission:
        complianceInventoryAreaDefinition(
          'software',
        ).permission,
      recordIdField:
        'productId',
      tabs: [
        tab(
          'overview',
          'Overview',
          'overview',
        ),
        tab(
          'versions',
          'Versions',
          'versions',
        ),
        tab(
          'installed-devices',
          'Installed Devices',
          'installations',
        ),
        tab(
          'authorization',
          'Authorization',
          'overview',
        ),
        tab(
          'changes',
          'Changes',
          'changes',
        ),
        tab(
          'reviews',
          'Reviews',
          'reviews',
        ),
        tab(
          'findings',
          'Findings',
          'linkedWork',
        ),
        tab(
          'history',
          'History',
          'governanceHistory',
        ),
        tab(
          'source-details',
          'Source Details',
          'sourceDetails',
        ),
      ],
    },
  ]

const definitionMap =
  new Map<
    ComplianceInventoryDetailArea,
    ComplianceInventoryDetailDefinition
  >(
    definitions.map(
      definition => [
        definition.area,
        definition,
      ],
    ),
  )

const guid =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

const emptyGuid =
  '00000000-0000-0000-0000-000000000000'

export const complianceInventoryDetailDefinitions =
  definitions

export function isComplianceInventoryDetailArea(
  value: string | null | undefined,
): value is ComplianceInventoryDetailArea {
  return Boolean(
    value &&
    definitionMap.has(
      value as ComplianceInventoryDetailArea,
    ),
  )
}

export function complianceInventoryDetailDefinition(
  area: ComplianceInventoryDetailArea,
) {
  const definition =
    definitionMap.get(
      area,
    )

  if (!definition) {
    throw new Error(
      `Unknown Compliance Operations inventory detail area: ${area}`,
    )
  }

  return definition
}

export function validComplianceInventoryRecordId(
  value: unknown,
): value is string {
  return (
    typeof value ===
      'string' &&
    guid.test(
      value,
    ) &&
    value.toLowerCase() !==
      emptyGuid
  )
}

export function complianceInventoryRecordId(
  area: ComplianceInventoryDetailArea,
  row: Readonly<Record<string, unknown>>,
) {
  const definition =
    complianceInventoryDetailDefinition(
      area,
    )

  const value =
    row[
      definition.recordIdField
    ]

  return validComplianceInventoryRecordId(
    value,
  )
    ? value
    : null
}

function normalizedReturnQuery(
  area: ComplianceInventoryDetailArea,
  query: string | null | undefined,
) {
  if (!query) {
    return null
  }

  const parsed =
    parseComplianceInventoryQueryState(
      new URLSearchParams(
        query,
      ),
    )

  if (
    parsed.area !==
    area
  ) {
    return null
  }

  return serializeComplianceInventoryQueryState(
    parsed,
  ).toString()
}

export function buildComplianceInventoryDetailPath(
  area: ComplianceInventoryDetailArea,
  recordId: string,
  returnQuery?: string | null,
) {
  if (
    !validComplianceInventoryRecordId(
      recordId,
    )
  ) {
    throw new Error(
      'A valid Compliance Operations inventory record identifier is required.',
    )
  }

  const definition =
    complianceInventoryDetailDefinition(
      area,
    )

  const base =
    `/compliance/inventory/${encodeURIComponent(
      definition.endpoint,
    )}/${encodeURIComponent(
      recordId,
    )}`

  const normalized =
    normalizedReturnQuery(
      area,
      returnQuery,
    )

  if (!normalized) {
    return base
  }

  const params =
    new URLSearchParams()

  params.set(
    'from',
    normalized,
  )

  return `${base}?${params.toString()}`
}

export function complianceInventoryReturnPath(
  area: ComplianceInventoryDetailArea,
  from: string | null | undefined,
) {
  const normalized =
    normalizedReturnQuery(
      area,
      from,
    )

  const query =
    normalized ??
    serializeComplianceInventoryQueryState(
      defaultComplianceInventoryQueryState(
        area,
      ),
    ).toString()

  return `/compliance/inventory?${query}`
}

export function complianceInventoryDetailVisible(
  permissions: readonly string[],
  area: ComplianceInventoryDetailArea,
) {
  return permissions.includes(
    complianceInventoryDetailDefinition(
      area,
    ).permission,
  )
}
