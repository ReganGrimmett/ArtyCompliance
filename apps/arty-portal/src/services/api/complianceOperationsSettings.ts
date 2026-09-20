import {
  apiClient,
} from './client'

import {
  getComplianceOperationsAccess,
} from './complianceOperationsAccess'

import {
  canComplianceOperation,
  complianceScopeKey,
  type ComplianceAccess,
  type ComplianceRequestScope,
} from '../../features/compliance/security/complianceOperationsAccess'

import {
  complianceSettingsSectionDefinition,
  complianceSettingsSectionDefinitions,
  type ComplianceSettingsSectionDefinition,
  type ComplianceSettingsSectionKey,
} from '../../features/compliance/models/complianceOperationsSettingsWorkspaceModel'

type JsonObject =
  Readonly<Record<string, unknown>>

export type ComplianceOperationsSettingsSection =
  Readonly<{
    sectionKey: ComplianceSettingsSectionKey
    displayName: string
    schemaVersion: number
    isDefault: boolean
    version: number
    concurrencyToken: string | null
    configuration: JsonObject
    updatedAtUtc: string | null
    canManage: boolean
  }>

export type ComplianceOperationsSettingsBundle =
  Readonly<{
    targetKind:
      'ProviderSelf'
      | 'Organization'
    targetId: string
    sections:
      readonly ComplianceOperationsSettingsSection[]
  }>

const guid =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

const emptyGuid =
  '00000000-0000-0000-0000-000000000000'

function object(
  value: unknown,
): value is Record<string, unknown> {
  return (
    value !==
      null &&
    typeof value ===
      'object' &&
    !Array.isArray(
      value,
    )
  )
}

function validId(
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

function requiredId(
  value: unknown,
  field: string,
) {
  if (!validId(value)) {
    throw new Error(
      `Compliance Operations settings field '${field}' is invalid.`,
    )
  }

  return value
}

function optionalId(
  value: unknown,
  field: string,
) {
  if (
    value ===
      null ||
    value ===
      undefined
  ) {
    return null
  }

  return requiredId(
    value,
    field,
  )
}

function requiredString(
  value: unknown,
  field: string,
) {
  if (
    typeof value !==
      'string'
  ) {
    throw new Error(
      `Compliance Operations settings field '${field}' is invalid.`,
    )
  }

  return value
}

function requiredInteger(
  value: unknown,
  field: string,
) {
  if (
    typeof value !==
      'number' ||
    !Number.isInteger(
      value,
    )
  ) {
    throw new Error(
      `Compliance Operations settings field '${field}' is invalid.`,
    )
  }

  return value
}

function requiredBoolean(
  value: unknown,
  field: string,
) {
  if (
    typeof value !==
      'boolean'
  ) {
    throw new Error(
      `Compliance Operations settings field '${field}' is invalid.`,
    )
  }

  return value
}

function optionalDate(
  value: unknown,
  field: string,
) {
  if (
    value ===
      null ||
    value ===
      undefined
  ) {
    return null
  }

  const date =
    requiredString(
      value,
      field,
    )

  if (
    Number.isNaN(
      Date.parse(
        date,
      ),
    )
  ) {
    throw new Error(
      `Compliance Operations settings field '${field}' is invalid.`,
    )
  }

  return date
}

function assertLiveScope(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  issuedKey: string,
  signal?: AbortSignal,
) {
  const live =
    readScope()

  if (
    signal?.aborted ||
    !live ||
    complianceScopeKey(
      live,
    ) !==
      issuedKey
  ) {
    throw new Error(
      'Compliance Operations workspace changed while settings were loading.',
    )
  }

  return live
}

async function authorizeSettings(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  signal?: AbortSignal,
) {
  const issued =
    readScope()

  const issuedKey =
    issued
      ? complianceScopeKey(
          issued,
        )
      : null

  if (
    !issued ||
    !issuedKey ||
    signal?.aborted
  ) {
    throw new Error(
      'An authorized Compliance Operations target is required.',
    )
  }

  const access =
    await getComplianceOperationsAccess(
      readScope,
      signal,
    )

  assertLiveScope(
    readScope,
    issuedKey,
    signal,
  )

  return {
    issued,
    issuedKey,
    access,
  }
}

function canViewDefinition(
  access:
    ComplianceAccess,
  scope:
    ComplianceRequestScope,
  definition:
    ComplianceSettingsSectionDefinition,
) {
  return canComplianceOperation(
    access,
    scope,
    definition.viewPermission,
  )
}

function canManageDefinition(
  access:
    ComplianceAccess,
  scope:
    ComplianceRequestScope,
  definition:
    ComplianceSettingsSectionDefinition,
) {
  return (
    scope.accessPath !==
      'ExternalGrant' &&
    canComplianceOperation(
      access,
      scope,
      definition.managePermission,
    )
  )
}

function parseSection(
  value: unknown,
  access:
    ComplianceAccess,
  scope:
    ComplianceRequestScope,
): ComplianceOperationsSettingsSection {
  if (!object(value)) {
    throw new Error(
      'Compliance Operations settings section response is invalid.',
    )
  }

  const rawKey =
    requiredString(
      value.sectionKey,
      'sectionKey',
    )

  const definition =
    complianceSettingsSectionDefinition(
      rawKey,
    )

  if (!definition) {
    throw new Error(
      'Compliance Operations settings returned an unknown section.',
    )
  }

  if (
    !canViewDefinition(
      access,
      scope,
      definition,
    )
  ) {
    throw new Error(
      'Compliance Operations settings disclosed a section outside the live permission set.',
    )
  }

  const schemaVersion =
    requiredInteger(
      value.schemaVersion,
      'schemaVersion',
    )

  const isDefault =
    requiredBoolean(
      value.isDefault,
      'isDefault',
    )

  const version =
    requiredInteger(
      value.version,
      'version',
    )

  const concurrencyToken =
    optionalId(
      value.concurrencyToken,
      'concurrencyToken',
    )

  if (
    schemaVersion <
      1 ||
    version <
      0
  ) {
    throw new Error(
      'Compliance Operations settings version metadata is invalid.',
    )
  }

  if (
    isDefault &&
    (
      version !==
        0 ||
      concurrencyToken !==
        null
    )
  ) {
    throw new Error(
      'Default Compliance Operations settings contain invalid persistence metadata.',
    )
  }

  if (
    !isDefault &&
    (
      version <
        1 ||
      concurrencyToken ===
        null
    )
  ) {
    throw new Error(
      'Persisted Compliance Operations settings contain invalid concurrency metadata.',
    )
  }

  if (
    !object(
      value.configuration,
    )
  ) {
    throw new Error(
      'Compliance Operations settings configuration must be an object.',
    )
  }

  return {
    sectionKey:
      definition.key,

    displayName:
      requiredString(
        value.displayName,
        'displayName',
      ),

    schemaVersion,
    isDefault,
    version,
    concurrencyToken,

    configuration:
      value.configuration,

    updatedAtUtc:
      optionalDate(
        value.updatedAtUtc,
        'updatedAtUtc',
      ),

    canManage:
      canManageDefinition(
        access,
        scope,
        definition,
      ),
  }
}

function parseBundle(
  value: unknown,
  access:
    ComplianceAccess,
  scope:
    ComplianceRequestScope,
): ComplianceOperationsSettingsBundle {
  if (
    !object(value) ||
    !Array.isArray(
      value.sections,
    )
  ) {
    throw new Error(
      'Compliance Operations settings bundle response is invalid.',
    )
  }

  const targetKind =
    requiredString(
      value.targetKind,
      'targetKind',
    )

  if (
    targetKind !==
      'Organization' &&
    targetKind !==
      'ProviderSelf'
  ) {
    throw new Error(
      'Compliance Operations settings target kind is invalid.',
    )
  }

  const targetId =
    requiredId(
      value.targetId,
      'targetId',
    )

  if (
    targetKind !==
      scope.target.kind ||
    targetId.toLowerCase() !==
      scope.target.id.toLowerCase()
  ) {
    throw new Error(
      'Compliance Operations settings response does not match the active target.',
    )
  }

  const sections =
    value.sections.map(
      section =>
        parseSection(
          section,
          access,
          scope,
        ),
    )

  if (
    new Set(
      sections.map(
        section =>
          section.sectionKey,
      ),
    ).size !==
      sections.length
  ) {
    throw new Error(
      'Compliance Operations settings response contains duplicate sections.',
    )
  }

  const order =
    new Map(
      complianceSettingsSectionDefinitions.map(
        (
          definition,
          index,
        ) => [
          definition.key,
          index,
        ],
      ),
    )

  sections.sort(
    (
      left,
      right,
    ) =>
      (
        order.get(
          left.sectionKey,
        ) ??
        Number.MAX_SAFE_INTEGER
      ) -
      (
        order.get(
          right.sectionKey,
        ) ??
        Number.MAX_SAFE_INTEGER
      ),
  )

  return {
    targetKind,
    targetId,
    sections,
  }
}

function settingsBase(
  scope:
    ComplianceRequestScope,
) {
  return `/api/compliance-operations/targets/${encodeURIComponent(
    scope.target.kind,
  )}/${encodeURIComponent(
    scope.target.id,
  )}/settings`
}

export async function getComplianceOperationsSettingsBundle(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  signal?: AbortSignal,
): Promise<ComplianceOperationsSettingsBundle> {
  const {
    issued,
    issuedKey,
    access,
  } =
    await authorizeSettings(
      readScope,
      signal,
    )

  const response =
    await apiClient.get<unknown>(
      settingsBase(
        issued,
      ),
      {
        signal,
      },
    )

  assertLiveScope(
    readScope,
    issuedKey,
    signal,
  )

  return parseBundle(
    response.data,
    access,
    issued,
  )
}

export async function getComplianceOperationsSettingsSection(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  sectionKey:
    ComplianceSettingsSectionKey,
  signal?: AbortSignal,
): Promise<ComplianceOperationsSettingsSection> {
  const definition =
    complianceSettingsSectionDefinition(
      sectionKey,
    )

  if (!definition) {
    throw new Error(
      'Compliance Operations settings section is invalid.',
    )
  }

  const {
    issued,
    issuedKey,
    access,
  } =
    await authorizeSettings(
      readScope,
      signal,
    )

  if (
    !canViewDefinition(
      access,
      issued,
      definition,
    )
  ) {
    throw new Error(
      'Compliance Operations settings section view permission is required.',
    )
  }

  const response =
    await apiClient.get<unknown>(
      `${settingsBase(
        issued,
      )}/${encodeURIComponent(
        definition.key,
      )}`,
      {
        signal,
      },
    )

  assertLiveScope(
    readScope,
    issuedKey,
    signal,
  )

  const parsed =
    parseSection(
      response.data,
      access,
      issued,
    )

  if (
    parsed.sectionKey !==
    definition.key
  ) {
    throw new Error(
      'Compliance Operations settings response does not match the requested section.',
    )
  }

  return parsed
}

export async function updateComplianceOperationsSettingsSection(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  request: Readonly<{
    sectionKey:
      ComplianceSettingsSectionKey
    expectedConcurrencyToken:
      string
      | null
    configuration:
      JsonObject
  }>,
  signal?: AbortSignal,
): Promise<ComplianceOperationsSettingsSection> {
  const definition =
    complianceSettingsSectionDefinition(
      request.sectionKey,
    )

  if (!definition) {
    throw new Error(
      'Compliance Operations settings section is invalid.',
    )
  }

  const {
    issued,
    issuedKey,
    access,
  } =
    await authorizeSettings(
      readScope,
      signal,
    )

  if (
    issued.accessPath ===
      'ExternalGrant' ||
    !canManageDefinition(
      access,
      issued,
      definition,
    )
  ) {
    throw new Error(
      'Compliance Operations settings manage permission is required.',
    )
  }

  if (
    request.expectedConcurrencyToken !==
      null &&
    !validId(
      request.expectedConcurrencyToken,
    )
  ) {
    throw new Error(
      'Compliance Operations settings concurrency token is invalid.',
    )
  }

  if (
    !object(
      request.configuration,
    )
  ) {
    throw new Error(
      'Compliance Operations settings configuration must be an object.',
    )
  }

  const response =
    await apiClient.put<unknown>(
      `${settingsBase(
        issued,
      )}/${encodeURIComponent(
        definition.key,
      )}`,
      {
        expectedConcurrencyToken:
          request.expectedConcurrencyToken,

        configuration:
          request.configuration,
      },
      {
        signal,
      },
    )

  assertLiveScope(
    readScope,
    issuedKey,
    signal,
  )

  const parsed =
    parseSection(
      response.data,
      access,
      issued,
    )

  if (
    parsed.sectionKey !==
    definition.key
  ) {
    throw new Error(
      'Updated Compliance Operations settings do not match the requested section.',
    )
  }

  return parsed
}

export function complianceOperationsSettingsErrorMessage(
  caught: unknown,
) {
  return caught instanceof
    Error
    ? caught.message
    : 'Compliance Operations settings operation failed.'
}