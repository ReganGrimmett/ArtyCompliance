import {
  apiClient,
} from './client'

export const applicabilityModes = [
  'Unrestricted',
  'Restricted',
] as const

export type ApplicabilityMode =
  (typeof applicabilityModes)[number]

export type ApplicabilityCatalogEntryView = {
  id: string
  stableKey: string
  name: string
  description: string | null
  sourceType: string
  targetOrganizationId?: string
  ownerOrganizationId?: string | null
  isBuiltIn?: boolean
  concurrencyToken?: string
}

export type ApplicabilityCatalogEntryResult = {
  id: string
  stableKey: string
  name: string
  sourceType: string
  targetOrganizationId: string
  ownerOrganizationId: string | null
  concurrencyToken: string
}

export type ArtifactApplicabilitySettings = {
  id: string
  targetOrganizationId: string
  requireTechnologyAssociations: boolean
  requireServiceAgreementAssociations: boolean
  concurrencyToken: string
}

export type CreateApplicabilityCatalogEntryRequest = {
  sourceType:
    | 'Provider'
    | 'Organization'
  stableKey: string
  name: string
  description: string | null
}

export type UpdateArtifactApplicabilitySettingsRequest = {
  requireTechnologyAssociations: boolean
  requireServiceAgreementAssociations: boolean
  expectedConcurrencyToken:
    string | null
}

export type AssessmentTechnologyScopeSelection = {
  inScopeTechnologyDefinitionId: string
  isInScope: boolean
  scopeReason: string | null
}

export type RequirementTechnologyScopeSelection = {
  inScopeTechnologyDefinitionId: string
  isInScope: boolean
  scopeReason: string | null
}

export type AssessmentServiceAgreementScopeView = {
  serviceAgreementDefinitionId: string
  scopeReason: string | null
}

export type RequirementTechnologyOverrideState = {
  hasOverride: boolean
  technologies:
    RequirementTechnologyScopeSelection[]
}

export type AssessmentApplicabilityMutationResult = {
  assessmentId: string
  versionNumber: number
  concurrencyToken: string
}

export type ReplaceAssessmentTechnologyScopeRequest = {
  expectedAssessmentConcurrencyToken: string
  technologies:
    AssessmentTechnologyScopeSelection[]
}

export type ReplaceAssessmentServiceAgreementsRequest = {
  expectedAssessmentConcurrencyToken: string
  serviceAgreementDefinitionIds:
    string[]
  scopeReason: string | null
}

export type SetRequirementTechnologyScopeRequest = {
  expectedAssessmentConcurrencyToken: string
  technologies:
    RequirementTechnologyScopeSelection[]
}

export type ClearRequirementTechnologyScopeRequest = {
  expectedAssessmentConcurrencyToken: string
}

type UnknownRecord =
  Record<string, unknown>

function asRecord(
  value: unknown,
): UnknownRecord | null {
  if (
    value === null ||
    typeof value !== 'object' ||
    Array.isArray(value)
  ) {
    return null
  }

  return value as UnknownRecord
}

function property(
  record: UnknownRecord,
  keys: readonly string[],
) {
  for (const key of keys) {
    if (key in record) {
      return record[key]
    }
  }

  return undefined
}

function stringProperty(
  record: UnknownRecord,
  keys: readonly string[],
) {
  const value =
    property(
      record,
      keys,
    )

  return typeof value === 'string'
    ? value
    : null
}

function nullableStringProperty(
  record: UnknownRecord,
  keys: readonly string[],
) {
  const value =
    property(
      record,
      keys,
    )

  if (
    value === null ||
    value === undefined
  ) {
    return null
  }

  return typeof value === 'string'
    ? value
    : null
}

function booleanProperty(
  record: UnknownRecord,
  keys: readonly string[],
) {
  const value =
    property(
      record,
      keys,
    )

  return typeof value === 'boolean'
    ? value
    : null
}

function arrayValue(
  value: unknown,
  keys: readonly string[],
) {
  if (Array.isArray(value)) {
    return value
  }

  const record =
    asRecord(value)

  if (!record) {
    return []
  }

  const nested =
    property(
      record,
      keys,
    )

  return Array.isArray(nested)
    ? nested
    : []
}

function normalizeTechnologySelection(
  value: unknown,
):
  AssessmentTechnologyScopeSelection {
  const record =
    asRecord(value)

  if (!record) {
    throw new Error(
      'Assessment technology scope response contains an invalid item.',
    )
  }

  const id =
    stringProperty(
      record,
      [
        'inScopeTechnologyDefinitionId',
        'InScopeTechnologyDefinitionId',
        'technologyDefinitionId',
        'TechnologyDefinitionId',
      ],
    )

  if (!id) {
    throw new Error(
      'Assessment technology scope response is missing a technology definition ID.',
    )
  }

  const isInScope =
    booleanProperty(
      record,
      [
        'isInScope',
        'IsInScope',
      ],
    )

  if (isInScope === null) {
    throw new Error(
      'Assessment technology scope response is missing explicit in-scope state.',
    )
  }

  return {
    inScopeTechnologyDefinitionId:
      id,
    isInScope,
    scopeReason:
      nullableStringProperty(
        record,
        [
          'scopeReason',
          'ScopeReason',
        ],
      ),
  }
}

function normalizeRequirementTechnologySelection(
  value: unknown,
):
  RequirementTechnologyScopeSelection {
  const normalized =
    normalizeTechnologySelection(
      value,
    )

  return {
    ...normalized,
  }
}

function normalizeServiceAgreementSelection(
  value: unknown,
):
  AssessmentServiceAgreementScopeView {
  if (typeof value === 'string') {
    return {
      serviceAgreementDefinitionId:
        value,
      scopeReason: null,
    }
  }

  const record =
    asRecord(value)

  if (!record) {
    throw new Error(
      'Assessment service agreement scope response contains an invalid item.',
    )
  }

  const id =
    stringProperty(
      record,
      [
        'serviceAgreementDefinitionId',
        'ServiceAgreementDefinitionId',
      ],
    )

  if (!id) {
    throw new Error(
      'Assessment service agreement scope response is missing a service agreement definition ID.',
    )
  }

  return {
    serviceAgreementDefinitionId:
      id,
    scopeReason:
      nullableStringProperty(
        record,
        [
          'scopeReason',
          'ScopeReason',
        ],
      ),
  }
}

function normalizeRequirementOverride(
  value: unknown,
):
  RequirementTechnologyOverrideState {
  const record =
    asRecord(value)

  if (!record) {
    throw new Error(
      'Requirement technology override response is invalid.',
    )
  }

  const hasOverride =
    booleanProperty(
      record,
      [
        'hasOverride',
        'HasOverride',
        'overrideExists',
        'OverrideExists',
        'isOverrideDefined',
        'IsOverrideDefined',
        'isOverridden',
        'IsOverridden',
        'hasTechnologyOverride',
        'HasTechnologyOverride',
      ],
    )

  if (hasOverride === null) {
    throw new Error(
      'Requirement technology override response does not expose explicit override state.',
    )
  }

  const technologies =
    arrayValue(
      value,
      [
        'technologies',
        'Technologies',
        'technologyScope',
        'TechnologyScope',
        'items',
        'Items',
      ],
    ).map(
      normalizeRequirementTechnologySelection,
    )

  return {
    hasOverride,
    technologies,
  }
}

export function artifactApplicabilityBase(
  organizationId: string,
) {
  return `/api/organizations/${organizationId}/artifact-applicability`
}

export function assessmentApplicabilityBase(
  organizationId: string,
  assessmentId: string,
) {
  return `/api/organizations/${organizationId}/assessments/${assessmentId}/applicability`
}

export async function listInScopeTechnologies(
  organizationId: string,
) {
  const response =
    await apiClient.get<
      ApplicabilityCatalogEntryView[]
    >(
      `${artifactApplicabilityBase(
        organizationId,
      )}/technologies`,
    )

  return response.data
}

export async function createInScopeTechnology(
  organizationId: string,
  request:
    CreateApplicabilityCatalogEntryRequest,
) {
  const response =
    await apiClient.post<
      ApplicabilityCatalogEntryResult
    >(
      `${artifactApplicabilityBase(
        organizationId,
      )}/technologies`,
      request,
    )

  return response.data
}

export async function listServiceAgreements(
  organizationId: string,
) {
  const response =
    await apiClient.get<
      ApplicabilityCatalogEntryView[]
    >(
      `${artifactApplicabilityBase(
        organizationId,
      )}/service-agreements`,
    )

  return response.data
}

export async function createServiceAgreement(
  organizationId: string,
  request:
    CreateApplicabilityCatalogEntryRequest,
) {
  const response =
    await apiClient.post<
      ApplicabilityCatalogEntryResult
    >(
      `${artifactApplicabilityBase(
        organizationId,
      )}/service-agreements`,
      request,
    )

  return response.data
}

export async function getApplicabilitySettings(
  organizationId: string,
) {
  const response =
    await apiClient.get<
      ArtifactApplicabilitySettings
    >(
      `${artifactApplicabilityBase(
        organizationId,
      )}/settings`,
    )

  return response.data
}

export async function updateApplicabilitySettings(
  organizationId: string,
  request:
    UpdateArtifactApplicabilitySettingsRequest,
) {
  const response =
    await apiClient.put<
      ArtifactApplicabilitySettings
    >(
      `${artifactApplicabilityBase(
        organizationId,
      )}/settings`,
      request,
    )

  return response.data
}

export async function listAssessmentTechnologyScope(
  organizationId: string,
  assessmentId: string,
) {
  const response =
    await apiClient.get<unknown>(
      `${assessmentApplicabilityBase(
        organizationId,
        assessmentId,
      )}/technologies`,
    )

  return arrayValue(
    response.data,
    [
      'technologies',
      'Technologies',
      'items',
      'Items',
    ],
  ).map(
    normalizeTechnologySelection,
  )
}

export async function replaceAssessmentTechnologyScope(
  organizationId: string,
  assessmentId: string,
  request:
    ReplaceAssessmentTechnologyScopeRequest,
) {
  const response =
    await apiClient.put<
      AssessmentApplicabilityMutationResult
    >(
      `${assessmentApplicabilityBase(
        organizationId,
        assessmentId,
      )}/technologies`,
      request,
    )

  return response.data
}

export async function listAssessmentServiceAgreementScope(
  organizationId: string,
  assessmentId: string,
) {
  const response =
    await apiClient.get<unknown>(
      `${assessmentApplicabilityBase(
        organizationId,
        assessmentId,
      )}/service-agreements`,
    )

  return arrayValue(
    response.data,
    [
      'serviceAgreements',
      'ServiceAgreements',
      'items',
      'Items',
    ],
  ).map(
    normalizeServiceAgreementSelection,
  )
}

export async function replaceAssessmentServiceAgreementScope(
  organizationId: string,
  assessmentId: string,
  request:
    ReplaceAssessmentServiceAgreementsRequest,
) {
  const response =
    await apiClient.put<
      AssessmentApplicabilityMutationResult
    >(
      `${assessmentApplicabilityBase(
        organizationId,
        assessmentId,
      )}/service-agreements`,
      request,
    )

  return response.data
}

export async function getRequirementTechnologyOverride(
  organizationId: string,
  assessmentId: string,
  assessmentFrameworkNodeId: string,
) {
  const response =
    await apiClient.get<unknown>(
      `${assessmentApplicabilityBase(
        organizationId,
        assessmentId,
      )}/requirements/${assessmentFrameworkNodeId}/technologies`,
    )

  return normalizeRequirementOverride(
    response.data,
  )
}

export async function setRequirementTechnologyOverride(
  organizationId: string,
  assessmentId: string,
  assessmentFrameworkNodeId: string,
  request:
    SetRequirementTechnologyScopeRequest,
) {
  const response =
    await apiClient.put<
      AssessmentApplicabilityMutationResult
    >(
      `${assessmentApplicabilityBase(
        organizationId,
        assessmentId,
      )}/requirements/${assessmentFrameworkNodeId}/technologies`,
      request,
    )

  return response.data
}

export async function clearRequirementTechnologyOverride(
  organizationId: string,
  assessmentId: string,
  assessmentFrameworkNodeId: string,
  request:
    ClearRequirementTechnologyScopeRequest,
) {
  const response =
    await apiClient.post<
      AssessmentApplicabilityMutationResult
    >(
      `${assessmentApplicabilityBase(
        organizationId,
        assessmentId,
      )}/requirements/${assessmentFrameworkNodeId}/technologies/clear`,
      request,
    )

  return response.data
}