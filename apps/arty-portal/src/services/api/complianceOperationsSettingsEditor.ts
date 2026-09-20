import {
  apiClient,
} from './client'

import type {
  ComplianceOperationsSettingsSection,
} from './complianceOperationsSettings'

export type ComplianceSettingsPrincipalOption = {
  kind: 'User' | 'Role'
  organizationId: string
  organizationName: string
  id: string
  displayName: string
  detail: string | null
}

export type ComplianceSettingsInventoryOption = {
  kind: 'User' | 'Device'
  id: string
  displayName: string
  detail: string | null
}

export type ComplianceSettingsSourceConnectionOption = {
  connectionId: string
  connectionVersionId: string
  key: string
  serviceType: string
  cloudEnvironment: string
  versionNumber: number
}

type PrincipalSelectorResponse = {
  sectionKey: string
  kind: string
  items: ComplianceSettingsPrincipalOption[]
}

type InventorySelectorResponse = {
  sectionKey: string
  kind: string
  items: ComplianceSettingsInventoryOption[]
}

type SourceConnectionSelectorResponse = {
  sectionKey: string
  items: ComplianceSettingsSourceConnectionOption[]
}

type SettingsServerSection =
  Omit<
    ComplianceOperationsSettingsSection,
    'canManage'
  >

function settingsBase(
  targetKind: string,
  targetId: string,
) {
  return (
    '/api/compliance-operations/targets/' +
    `${encodeURIComponent(targetKind)}/` +
    `${encodeURIComponent(targetId)}/settings`
  )
}

function settingsSectionPath(
  targetKind: string,
  targetId: string,
  sectionKey: string,
) {
  return (
    `${settingsBase(
      targetKind,
      targetId,
    )}/${encodeURIComponent(sectionKey)}`
  )
}

function selectorQuery(
  search: string,
  take: number,
) {
  const params =
    new URLSearchParams()

  const normalizedSearch =
    search.trim()

  if (normalizedSearch) {
    params.set(
      'search',
      normalizedSearch.slice(
        0,
        200,
      ),
    )
  }

  params.set(
    'take',
    String(
      Math.max(
        1,
        Math.min(
          50,
          take,
        ),
      ),
    ),
  )

  return params
}

function assertSectionKey(
  expected: string,
  actual: string,
) {
  if (
    actual !==
    expected
  ) {
    throw new Error(
      'Compliance Operations Settings selector returned a different section.',
    )
  }
}

export async function getComplianceSettingsEditorSection(
  targetKind: string,
  targetId: string,
  sectionKey: string,
  canManage: boolean,
  signal?: AbortSignal,
): Promise<ComplianceOperationsSettingsSection> {
  const response =
    await apiClient.get<SettingsServerSection>(
      settingsSectionPath(
        targetKind,
        targetId,
        sectionKey,
      ),
      {
        signal,
      },
    )

  assertSectionKey(
    sectionKey,
    response.data.sectionKey,
  )

  return {
    ...response.data,
    canManage,
  }
}

export async function saveComplianceSettingsEditorSection(
  targetKind: string,
  targetId: string,
  sectionKey: string,
  expectedConcurrencyToken: string | null,
  configuration: Record<string, unknown>,
  canManage: boolean,
): Promise<ComplianceOperationsSettingsSection> {
  const response =
    await apiClient.put<SettingsServerSection>(
      settingsSectionPath(
        targetKind,
        targetId,
        sectionKey,
      ),
      {
        expectedConcurrencyToken,
        configuration,
      },
    )

  assertSectionKey(
    sectionKey,
    response.data.sectionKey,
  )

  return {
    ...response.data,
    canManage,
  }
}

export async function listComplianceSettingsPrincipalOptions(
  targetKind: string,
  targetId: string,
  sectionKey: string,
  kind: 'User' | 'Role',
  search = '',
  take = 25,
  signal?: AbortSignal,
): Promise<ComplianceSettingsPrincipalOption[]> {
  const params =
    selectorQuery(
      search,
      take,
    )

  params.set(
    'kind',
    kind,
  )

  const response =
    await apiClient.get<PrincipalSelectorResponse>(
      `${
        settingsSectionPath(
          targetKind,
          targetId,
          sectionKey,
        )
      }/selectors/principals?${params.toString()}`,
      {
        signal,
      },
    )

  assertSectionKey(
    sectionKey,
    response.data.sectionKey,
  )

  if (
    response.data.kind !==
    kind
  ) {
    throw new Error(
      'Compliance Operations Settings principal selector returned a different kind.',
    )
  }

  return response.data.items
}

export async function listComplianceSettingsInventoryOptions(
  targetKind: string,
  targetId: string,
  sectionKey: string,
  kind: 'User' | 'Device',
  search = '',
  take = 25,
  signal?: AbortSignal,
): Promise<ComplianceSettingsInventoryOption[]> {
  const params =
    selectorQuery(
      search,
      take,
    )

  params.set(
    'kind',
    kind,
  )

  const response =
    await apiClient.get<InventorySelectorResponse>(
      `${
        settingsSectionPath(
          targetKind,
          targetId,
          sectionKey,
        )
      }/selectors/inventory?${params.toString()}`,
      {
        signal,
      },
    )

  assertSectionKey(
    sectionKey,
    response.data.sectionKey,
  )

  if (
    response.data.kind !==
    kind
  ) {
    throw new Error(
      'Compliance Operations Settings inventory selector returned a different kind.',
    )
  }

  return response.data.items
}

export async function listComplianceSettingsSourceConnectionOptions(
  targetKind: string,
  targetId: string,
  sectionKey: string,
  search = '',
  take = 25,
  signal?: AbortSignal,
): Promise<ComplianceSettingsSourceConnectionOption[]> {
  const params =
    selectorQuery(
      search,
      take,
    )

  const response =
    await apiClient.get<SourceConnectionSelectorResponse>(
      `${
        settingsSectionPath(
          targetKind,
          targetId,
          sectionKey,
        )
      }/selectors/source-connections?${params.toString()}`,
      {
        signal,
      },
    )

  assertSectionKey(
    sectionKey,
    response.data.sectionKey,
  )

  return response.data.items
}