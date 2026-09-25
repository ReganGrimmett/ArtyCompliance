import {
  apiClient,
} from './client'

import {
  getComplianceOperationsAccess,
} from './complianceOperationsAccess'

import {
  canComplianceOperation,
  canComplianceSubject,
  complianceScopeKey,
  type ComplianceAccess,
  type ComplianceRequestScope,
} from '../../features/compliance/security/complianceOperationsAccess'

import {
  complianceOperationsPermissions as P,
} from '../../features/compliance/security/complianceOperationsPermissions'

import {
  buildComplianceChangeReviewApiQuery,
  isComplianceChangeReviewCategory,
  isComplianceChangeReviewStatus,
  type ComplianceChangeReviewCategory,
  type ComplianceChangeReviewQueryState,
} from '../../features/compliance/models/complianceOperationsChangeReviewWorkspaceModel'

type JsonObject =
  Record<string, unknown>

export type ComplianceOperationsReviewUserReference =
  Readonly<{
    visible: boolean
    userId: string | null
    displayName: string | null
    userPrincipalName: string | null
  }>

export type ComplianceOperationsReviewLinkedWorkReference =
  Readonly<{
    kind: 'Task' | 'Finding' | 'POAM'
    id: string
  }>

export type ComplianceOperationsChangeReviewCapabilities =
  Readonly<{
    canExport: boolean
    canViewSourceEvidence: boolean
    canApprove: boolean
    canDecline: boolean
    canBulkApprove: boolean
    canManageSupportCase: boolean
  }>

export type ComplianceOperationsChangeReviewsSummary =
  Readonly<{
    total: number
    pending: number
    approved: number
    declined: number
    resolved: number
    overdue: number
    assignedToCurrentUser: number
  }>

export type ComplianceOperationsChangeReviewListItem =
  Readonly<{
    id: string
    friendlyNumber: string
    changeType: string
    categoryKey: ComplianceChangeReviewCategory
    subjectObjectKind: string
    subjectObjectId: string
    title: string
    status: 'Pending' | 'Approved' | 'Declined' | 'Resolved'
    assignedReviewer: ComplianceOperationsReviewUserReference
    assignedToCurrentUser: boolean
    dueAtUtc: string | null
    supportCaseReference: string | null
    supportCaseUrl: string | null
    linkedWork: ComplianceOperationsReviewLinkedWorkReference | null
    sourceKey: string | null
    detectedAtUtc: string
    createdAtUtc: string
    updatedAtUtc: string
    concurrencyToken: string
    capabilities: ComplianceOperationsChangeReviewCapabilities
  }>

export type ComplianceOperationsChangeReviewsListResponse =
  Readonly<{
    summary: ComplianceOperationsChangeReviewsSummary
    items: readonly ComplianceOperationsChangeReviewListItem[]
    page: number
    pageSize: number
    totalCount: number
    sort: string
    direction: 'asc' | 'desc'
  }>

export type ComplianceOperationsChangeReviewSourceEvidence =
  Readonly<{
    normalizedChangeId: string
    sourceKey: string
    sourceAuthorityKey: string
    sourceBindingId: string | null
    beforeObservationId: string | null
    triggerObservationId: string | null
    automationConditionId: string | null
    softwareGovernanceHistoryId: string | null
    serviceAccountGovernanceHistoryId: string | null
    beforeSnapshotJson: string | null
    afterSnapshotJson: string | null
  }>

export type ComplianceOperationsChangeReviewRecipientDetail =
  Readonly<{
    id: string
    principalKind: string
    principalId: string | null
    resolutionSource: string
    createdAtUtc: string
  }>

export type ComplianceOperationsChangeReviewEventDetail =
  Readonly<{
    id: string
    eventType: string
    actorUser: ComplianceOperationsReviewUserReference
    actorOrganizationId: string | null
    accessPath: string | null
    designation: string | null
    accessGrantId: string | null
    reason: string | null
    detailsJson: string | null
    occurredAtUtc: string
  }>

export type ComplianceOperationsChangeReviewDetailResponse =
  Readonly<{
    overview: ComplianceOperationsChangeReviewListItem
    decisionReason: string | null
    decisionActor: ComplianceOperationsReviewUserReference
    decidedAtUtc: string | null
    resolvedAtUtc: string | null
    sourceEvidence: ComplianceOperationsChangeReviewSourceEvidence | null
    recipients: readonly ComplianceOperationsChangeReviewRecipientDetail[]
    events: readonly ComplianceOperationsChangeReviewEventDetail[]
  }>

export type ComplianceChangeReviewLifecycleResult =
  Readonly<{
    changeReviewId: string
    friendlyNumber: string
    status: string
    concurrencyToken: string
    updatedAtUtc: string
    resolvedAtUtc: string | null
    assignedReviewerUserId: string | null
    linkedWorkKind: string | null
    linkedWorkId: string | null
    supportCaseReference: string | null
    supportCaseUrl: string | null
  }>

export type ComplianceChangeReviewBulkApproveItem =
  Readonly<{
    changeReviewId: string
    expectedConcurrencyToken: string
    categoryKey: ComplianceChangeReviewCategory
    reason?: string | null
  }>

export type ComplianceChangeReviewBulkApproveItemResult =
  Readonly<{
    changeReviewId: string
    succeeded: boolean
    review: ComplianceChangeReviewLifecycleResult | null
    errorStatusCode: number | null
    errorCode: string | null
    error: string | null
  }>

export type ComplianceChangeReviewBulkApproveResult =
  Readonly<{
    requestedCount: number
    succeededCount: number
    failedCount: number
    items: readonly ComplianceChangeReviewBulkApproveItemResult[]
  }>

const guid =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

const emptyGuid =
  '00000000-0000-0000-0000-000000000000'

function object(
  value: unknown,
): value is JsonObject {
  return (
    value !== null &&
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

function requiredString(
  value: unknown,
  field: string,
) {
  if (
    typeof value !==
      'string' ||
    !value.trim()
  ) {
    throw new Error(
      `Change Review response field '${field}' is invalid.`,
    )
  }

  return value
}

function optionalString(
  value: unknown,
  field: string,
): string | null {
  if (
    value ===
      null ||
    value ===
      undefined
  ) {
    return null
  }

  if (
    typeof value !==
    'string'
  ) {
    throw new Error(
      `Change Review response field '${field}' is invalid.`,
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
      `Change Review response field '${field}' is invalid.`,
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
    ) ||
    value < 0
  ) {
    throw new Error(
      `Change Review response field '${field}' is invalid.`,
    )
  }

  return value
}

function requiredId(
  value: unknown,
  field: string,
) {
  if (!validId(value)) {
    throw new Error(
      `Change Review response field '${field}' is invalid.`,
    )
  }

  return value
}

function optionalId(
  value: unknown,
  field: string,
): string | null {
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

function requiredDate(
  value: unknown,
  field: string,
) {
  const parsed =
    requiredString(
      value,
      field,
    )

  if (
    !Number.isFinite(
      Date.parse(
        parsed,
      ),
    )
  ) {
    throw new Error(
      `Change Review response field '${field}' is invalid.`,
    )
  }

  return parsed
}

function optionalDate(
  value: unknown,
  field: string,
): string | null {
  if (
    value ===
      null ||
    value ===
      undefined
  ) {
    return null
  }

  return requiredDate(
    value,
    field,
  )
}

function parseUserReference(
  value: unknown,
): ComplianceOperationsReviewUserReference {
  if (!object(value)) {
    throw new Error(
      'Change Review user reference is invalid.',
    )
  }

  const visible =
    requiredBoolean(
      value.visible,
      'user.visible',
    )

  const userId =
    optionalId(
      value.userId,
      'user.userId',
    )

  const displayName =
    optionalString(
      value.displayName,
      'user.displayName',
    )

  const userPrincipalName =
    optionalString(
      value.userPrincipalName,
      'user.userPrincipalName',
    )

  if (
    !visible &&
    (
      userId !== null ||
      displayName !== null ||
      userPrincipalName !== null
    )
  ) {
    throw new Error(
      'Restricted Change Review user references must not disclose identity data.',
    )
  }

  return {
    visible,
    userId,
    displayName,
    userPrincipalName,
  }
}

function parseLinkedWork(
  value: unknown,
): ComplianceOperationsReviewLinkedWorkReference | null {
  if (
    value ===
      null ||
    value ===
      undefined
  ) {
    return null
  }

  if (!object(value)) {
    throw new Error(
      'Change Review linked remediation reference is invalid.',
    )
  }

  const kind =
    requiredString(
      value.kind,
      'linkedWork.kind',
    )

  if (
    kind !==
      'Task' &&
    kind !==
      'Finding' &&
    kind !==
      'POAM'
  ) {
    throw new Error(
      'Change Review linked remediation kind is invalid.',
    )
  }

  return {
    kind,
    id:
      requiredId(
        value.id,
        'linkedWork.id',
      ),
  }
}

function parseCapabilities(
  value: unknown,
): ComplianceOperationsChangeReviewCapabilities {
  if (!object(value)) {
    throw new Error(
      'Change Review capabilities are invalid.',
    )
  }

  return {
    canExport:
      requiredBoolean(
        value.canExport,
        'capabilities.canExport',
      ),
    canViewSourceEvidence:
      requiredBoolean(
        value.canViewSourceEvidence,
        'capabilities.canViewSourceEvidence',
      ),
    canApprove:
      requiredBoolean(
        value.canApprove,
        'capabilities.canApprove',
      ),
    canDecline:
      requiredBoolean(
        value.canDecline,
        'capabilities.canDecline',
      ),
    canBulkApprove:
      requiredBoolean(
        value.canBulkApprove,
        'capabilities.canBulkApprove',
      ),
    canManageSupportCase:
      requiredBoolean(
        value.canManageSupportCase,
        'capabilities.canManageSupportCase',
      ),
  }
}

function effectiveCapabilities(
  server:
    ComplianceOperationsChangeReviewCapabilities,
  access:
    ComplianceAccess,
  scope:
    ComplianceRequestScope,
  category:
    ComplianceChangeReviewCategory,
): ComplianceOperationsChangeReviewCapabilities {
  return {
    canExport:
      server.canExport &&
      canComplianceSubject(
        access,
        scope,
        P.changeReviewsExport,
        category,
      ),
    canViewSourceEvidence:
      server.canViewSourceEvidence &&
      canComplianceSubject(
        access,
        scope,
        P.changeReviewsViewSourceEvidence,
        category,
      ),
    canApprove:
      server.canApprove &&
      canComplianceSubject(
        access,
        scope,
        P.changeReviewsApprove,
        category,
      ),
    canDecline:
      server.canDecline &&
      canComplianceSubject(
        access,
        scope,
        P.changeReviewsDecline,
        category,
      ),
    canBulkApprove:
      server.canBulkApprove &&
      canComplianceSubject(
        access,
        scope,
        P.changeReviewsBulkApprove,
        category,
      ),
    canManageSupportCase:
      server.canManageSupportCase &&
      canComplianceSubject(
        access,
        scope,
        P.changeReviewsManageSupportCase,
        category,
      ),
  }
}

function parseListItem(
  value: unknown,
  access:
    ComplianceAccess,
  scope:
    ComplianceRequestScope,
): ComplianceOperationsChangeReviewListItem {
  if (!object(value)) {
    throw new Error(
      'Change Review list item is invalid.',
    )
  }

  if (
    !isComplianceChangeReviewCategory(
      value.categoryKey,
    )
  ) {
    throw new Error(
      'Change Review category is invalid.',
    )
  }

  if (
    !isComplianceChangeReviewStatus(
      value.status,
    )
  ) {
    throw new Error(
      'Change Review status is invalid.',
    )
  }

  const categoryKey =
    value.categoryKey

  const capabilities =
    effectiveCapabilities(
      parseCapabilities(
        value.capabilities,
      ),
      access,
      scope,
      categoryKey,
    )

  const sourceKey =
    optionalString(
      value.sourceKey,
      'sourceKey',
    )

  if (
    !capabilities.canViewSourceEvidence &&
    sourceKey !==
      null
  ) {
    throw new Error(
      'Restricted Change Review source data was unexpectedly disclosed.',
    )
  }

  return {
    id:
      requiredId(
        value.id,
        'id',
      ),
    friendlyNumber:
      requiredString(
        value.friendlyNumber,
        'friendlyNumber',
      ),
    changeType:
      requiredString(
        value.changeType,
        'changeType',
      ),
    categoryKey,
    subjectObjectKind:
      requiredString(
        value.subjectObjectKind,
        'subjectObjectKind',
      ),
    subjectObjectId:
      requiredId(
        value.subjectObjectId,
        'subjectObjectId',
      ),
    title:
      requiredString(
        value.title,
        'title',
      ),
    status:
      value.status,
    assignedReviewer:
      parseUserReference(
        value.assignedReviewer,
      ),
    assignedToCurrentUser:
      requiredBoolean(
        value.assignedToCurrentUser,
        'assignedToCurrentUser',
      ),
    dueAtUtc:
      optionalDate(
        value.dueAtUtc,
        'dueAtUtc',
      ),
    supportCaseReference:
      optionalString(
        value.supportCaseReference,
        'supportCaseReference',
      ),
    supportCaseUrl:
      optionalString(
        value.supportCaseUrl,
        'supportCaseUrl',
      ),
    linkedWork:
      parseLinkedWork(
        value.linkedWork,
      ),
    sourceKey,
    detectedAtUtc:
      requiredDate(
        value.detectedAtUtc,
        'detectedAtUtc',
      ),
    createdAtUtc:
      requiredDate(
        value.createdAtUtc,
        'createdAtUtc',
      ),
    updatedAtUtc:
      requiredDate(
        value.updatedAtUtc,
        'updatedAtUtc',
      ),
    concurrencyToken:
      requiredId(
        value.concurrencyToken,
        'concurrencyToken',
      ),
    capabilities,
  }
}

function parseSummary(
  value: unknown,
): ComplianceOperationsChangeReviewsSummary {
  if (!object(value)) {
    throw new Error(
      'Change Review summary is invalid.',
    )
  }

  return {
    total:
      requiredInteger(
        value.total,
        'summary.total',
      ),
    pending:
      requiredInteger(
        value.pending,
        'summary.pending',
      ),
    approved:
      requiredInteger(
        value.approved,
        'summary.approved',
      ),
    declined:
      requiredInteger(
        value.declined,
        'summary.declined',
      ),
    resolved:
      requiredInteger(
        value.resolved,
        'summary.resolved',
      ),
    overdue:
      requiredInteger(
        value.overdue,
        'summary.overdue',
      ),
    assignedToCurrentUser:
      requiredInteger(
        value.assignedToCurrentUser,
        'summary.assignedToCurrentUser',
      ),
  }
}

function parseListResponse(
  value: unknown,
  access:
    ComplianceAccess,
  scope:
    ComplianceRequestScope,
): ComplianceOperationsChangeReviewsListResponse {
  if (
    !object(value) ||
    !Array.isArray(
      value.items,
    )
  ) {
    throw new Error(
      'Change Review list response is invalid.',
    )
  }

  const direction =
    requiredString(
      value.direction,
      'direction',
    )

  if (
    direction !==
      'asc' &&
    direction !==
      'desc'
  ) {
    throw new Error(
      'Change Review sort direction is invalid.',
    )
  }

  return {
    summary:
      parseSummary(
        value.summary,
      ),
    items:
      value.items.map(
        item =>
          parseListItem(
            item,
            access,
            scope,
          ),
      ),
    page:
      requiredInteger(
        value.page,
        'page',
      ),
    pageSize:
      requiredInteger(
        value.pageSize,
        'pageSize',
      ),
    totalCount:
      requiredInteger(
        value.totalCount,
        'totalCount',
      ),
    sort:
      requiredString(
        value.sort,
        'sort',
      ),
    direction,
  }
}

function parseSourceEvidence(
  value: unknown,
): ComplianceOperationsChangeReviewSourceEvidence {
  if (!object(value)) {
    throw new Error(
      'Change Review source evidence is invalid.',
    )
  }

  return {
    normalizedChangeId:
      requiredId(
        value.normalizedChangeId,
        'sourceEvidence.normalizedChangeId',
      ),
    sourceKey:
      requiredString(
        value.sourceKey,
        'sourceEvidence.sourceKey',
      ),
    sourceAuthorityKey:
      requiredString(
        value.sourceAuthorityKey,
        'sourceEvidence.sourceAuthorityKey',
      ),
    sourceBindingId:
      optionalId(
        value.sourceBindingId,
        'sourceEvidence.sourceBindingId',
      ),
    beforeObservationId:
      optionalId(
        value.beforeObservationId,
        'sourceEvidence.beforeObservationId',
      ),
    triggerObservationId:
      optionalId(
        value.triggerObservationId,
        'sourceEvidence.triggerObservationId',
      ),
    automationConditionId:
      optionalId(
        value.automationConditionId,
        'sourceEvidence.automationConditionId',
      ),
    softwareGovernanceHistoryId:
      optionalId(
        value.softwareGovernanceHistoryId,
        'sourceEvidence.softwareGovernanceHistoryId',
      ),
    serviceAccountGovernanceHistoryId:
      optionalId(
        value.serviceAccountGovernanceHistoryId,
        'sourceEvidence.serviceAccountGovernanceHistoryId',
      ),
    beforeSnapshotJson:
      optionalString(
        value.beforeSnapshotJson,
        'sourceEvidence.beforeSnapshotJson',
      ),
    afterSnapshotJson:
      optionalString(
        value.afterSnapshotJson,
        'sourceEvidence.afterSnapshotJson',
      ),
  }
}

function parseRecipient(
  value: unknown,
): ComplianceOperationsChangeReviewRecipientDetail {
  if (!object(value)) {
    throw new Error(
      'Change Review recipient is invalid.',
    )
  }

  return {
    id:
      requiredId(
        value.id,
        'recipient.id',
      ),
    principalKind:
      requiredString(
        value.principalKind,
        'recipient.principalKind',
      ),
    principalId:
      optionalId(
        value.principalId,
        'recipient.principalId',
      ),
    resolutionSource:
      requiredString(
        value.resolutionSource,
        'recipient.resolutionSource',
      ),
    createdAtUtc:
      requiredDate(
        value.createdAtUtc,
        'recipient.createdAtUtc',
      ),
  }
}

function parseEvent(
  value: unknown,
): ComplianceOperationsChangeReviewEventDetail {
  if (!object(value)) {
    throw new Error(
      'Change Review event is invalid.',
    )
  }

  return {
    id:
      requiredId(
        value.id,
        'event.id',
      ),
    eventType:
      requiredString(
        value.eventType,
        'event.eventType',
      ),
    actorUser:
      parseUserReference(
        value.actorUser,
      ),
    actorOrganizationId:
      optionalId(
        value.actorOrganizationId,
        'event.actorOrganizationId',
      ),
    accessPath:
      optionalString(
        value.accessPath,
        'event.accessPath',
      ),
    designation:
      optionalString(
        value.designation,
        'event.designation',
      ),
    accessGrantId:
      optionalId(
        value.accessGrantId,
        'event.accessGrantId',
      ),
    reason:
      optionalString(
        value.reason,
        'event.reason',
      ),
    detailsJson:
      optionalString(
        value.detailsJson,
        'event.detailsJson',
      ),
    occurredAtUtc:
      requiredDate(
        value.occurredAtUtc,
        'event.occurredAtUtc',
      ),
  }
}

function parseDetailResponse(
  value: unknown,
  access:
    ComplianceAccess,
  scope:
    ComplianceRequestScope,
): ComplianceOperationsChangeReviewDetailResponse {
  if (
    !object(value) ||
    !Array.isArray(
      value.recipients,
    ) ||
    !Array.isArray(
      value.events,
    )
  ) {
    throw new Error(
      'Change Review detail response is invalid.',
    )
  }

  const overview =
    parseListItem(
      value.overview,
      access,
      scope,
    )

  const sourceEvidence =
    value.sourceEvidence ===
      null ||
    value.sourceEvidence ===
      undefined
      ? null
      : parseSourceEvidence(
          value.sourceEvidence,
        )

  if (
    !overview
      .capabilities
      .canViewSourceEvidence &&
    sourceEvidence !==
      null
  ) {
    throw new Error(
      'Restricted Change Review source evidence was unexpectedly disclosed.',
    )
  }

  return {
    overview,
    decisionReason:
      optionalString(
        value.decisionReason,
        'decisionReason',
      ),
    decisionActor:
      parseUserReference(
        value.decisionActor,
      ),
    decidedAtUtc:
      optionalDate(
        value.decidedAtUtc,
        'decidedAtUtc',
      ),
    resolvedAtUtc:
      optionalDate(
        value.resolvedAtUtc,
        'resolvedAtUtc',
      ),
    sourceEvidence,
    recipients:
      value.recipients.map(
        parseRecipient,
      ),
    events:
      value.events.map(
        parseEvent,
      ),
  }
}

function parseLifecycleResult(
  value: unknown,
): ComplianceChangeReviewLifecycleResult {
  if (!object(value)) {
    throw new Error(
      'Change Review lifecycle response is invalid.',
    )
  }

  return {
    changeReviewId:
      requiredId(
        value.changeReviewId,
        'changeReviewId',
      ),
    friendlyNumber:
      requiredString(
        value.friendlyNumber,
        'friendlyNumber',
      ),
    status:
      requiredString(
        value.status,
        'status',
      ),
    concurrencyToken:
      requiredId(
        value.concurrencyToken,
        'concurrencyToken',
      ),
    updatedAtUtc:
      requiredDate(
        value.updatedAtUtc,
        'updatedAtUtc',
      ),
    resolvedAtUtc:
      optionalDate(
        value.resolvedAtUtc,
        'resolvedAtUtc',
      ),
    assignedReviewerUserId:
      optionalId(
        value.assignedReviewerUserId,
        'assignedReviewerUserId',
      ),
    linkedWorkKind:
      optionalString(
        value.linkedWorkKind,
        'linkedWorkKind',
      ),
    linkedWorkId:
      optionalId(
        value.linkedWorkId,
        'linkedWorkId',
      ),
    supportCaseReference:
      optionalString(
        value.supportCaseReference,
        'supportCaseReference',
      ),
    supportCaseUrl:
      optionalString(
        value.supportCaseUrl,
        'supportCaseUrl',
      ),
  }
}

function parseBulkResult(
  value: unknown,
): ComplianceChangeReviewBulkApproveResult {
  if (
    !object(value) ||
    !Array.isArray(
      value.items,
    )
  ) {
    throw new Error(
      'Change Review bulk approval response is invalid.',
    )
  }

  const items =
    value.items.map(
      item => {
        if (!object(item)) {
          throw new Error(
            'Change Review bulk approval item is invalid.',
          )
        }

        return {
          changeReviewId:
            requiredId(
              item.changeReviewId,
              'bulk.changeReviewId',
            ),
          succeeded:
            requiredBoolean(
              item.succeeded,
              'bulk.succeeded',
            ),
          review:
            item.review ===
              null ||
            item.review ===
              undefined
              ? null
              : parseLifecycleResult(
                  item.review,
                ),
          errorStatusCode:
            item.errorStatusCode ===
              null ||
            item.errorStatusCode ===
              undefined
              ? null
              : requiredInteger(
                  item.errorStatusCode,
                  'bulk.errorStatusCode',
                ),
          errorCode:
            optionalString(
              item.errorCode,
              'bulk.errorCode',
            ),
          error:
            optionalString(
              item.error,
              'bulk.error',
            ),
        }
      },
    )

  return {
    requestedCount:
      requiredInteger(
        value.requestedCount,
        'requestedCount',
      ),
    succeededCount:
      requiredInteger(
        value.succeededCount,
        'succeededCount',
      ),
    failedCount:
      requiredInteger(
        value.failedCount,
        'failedCount',
      ),
    items,
  }
}

function readIssuedScope(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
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
    !issuedKey
  ) {
    throw new Error(
      'An authorized Compliance Operations target is required.',
    )
  }

  return {
    issued,
    issuedKey,
  }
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
      'Compliance Operations workspace changed while Change Review data was loading.',
    )
  }

  return live
}

async function authorizeRead(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  signal?: AbortSignal,
) {
  const {
    issued,
    issuedKey,
  } =
    readIssuedScope(
      readScope,
    )

  const access =
    await getComplianceOperationsAccess(
      readScope,
      signal,
    )

  if (
    !canComplianceOperation(
      access,
      issued,
      P.changeReviewsView,
    )
  ) {
    throw new Error(
      'Change Review view permission is required.',
    )
  }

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

async function authorizeOrganizationMutation(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  permission: string,
  category:
    ComplianceChangeReviewCategory,
  signal?: AbortSignal,
) {
  const {
    issued,
    issuedKey,
  } =
    readIssuedScope(
      readScope,
    )

  if (
    issued.target.kind !==
    'Organization'
  ) {
    throw new Error(
      'This governed Change Review action requires an Organization target.',
    )
  }

  const access =
    await getComplianceOperationsAccess(
      readScope,
      signal,
    )

  if (
    !canComplianceSubject(
      access,
      issued,
      permission,
      category,
    )
  ) {
    throw new Error(
      'The active security context is not authorized for this Change Review action.',
    )
  }

  assertLiveScope(
    readScope,
    issuedKey,
    signal,
  )

  return {
    issued,
    issuedKey,
  }
}

function organizationMutationBase(
  organizationId: string,
) {
  return `/api/organizations/${encodeURIComponent(
    organizationId,
  )}/compliance-operations/change-reviews`
}

function normalizeReason(
  value: string | null | undefined,
  required:
    boolean,
) {
  const normalized =
    value?.trim() ??
    ''

  if (
    required &&
    !normalized
  ) {
    throw new Error(
      'A reason is required.',
    )
  }

  if (
    normalized.length >
    4000
  ) {
    throw new Error(
      'Change Review reason cannot exceed 4000 characters.',
    )
  }

  return normalized ||
    null
}

function normalizeSupportText(
  value: string | null | undefined,
  maximum: number,
  label: string,
) {
  const normalized =
    value?.trim() ??
    ''

  if (
    normalized.length >
    maximum
  ) {
    throw new Error(
      `${label} cannot exceed ${maximum} characters.`,
    )
  }

  return normalized ||
    null
}

function normalizeSupportUrl(
  value: string | null | undefined,
) {
  const normalized =
    normalizeSupportText(
      value,
      2000,
      'Support case URL',
    )

  if (!normalized) {
    return null
  }

  let parsed: URL

  try {
    parsed =
      new URL(
        normalized,
      )
  }
  catch {
    throw new Error(
      'Support case URL must be an absolute HTTP or HTTPS URL.',
    )
  }

  if (
    parsed.protocol !==
      'https:' &&
    parsed.protocol !==
      'http:'
  ) {
    throw new Error(
      'Support case URL must be an absolute HTTP or HTTPS URL.',
    )
  }

  return normalized
}

export async function getComplianceOperationsChangeReviews(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  state:
    ComplianceChangeReviewQueryState,
  signal?: AbortSignal,
): Promise<ComplianceOperationsChangeReviewsListResponse> {
  const {
    issued,
    issuedKey,
    access,
  } =
    await authorizeRead(
      readScope,
      signal,
    )

  const query =
    buildComplianceChangeReviewApiQuery(
      state,
    )

  const response =
    await apiClient.get<unknown>(
      `/api/compliance-operations/targets/${encodeURIComponent(
        issued.target.kind,
      )}/${encodeURIComponent(
        issued.target.id,
      )}/change-reviews?${query.toString()}`,
      {
        signal,
      },
    )

  assertLiveScope(
    readScope,
    issuedKey,
    signal,
  )

  return parseListResponse(
    response.data,
    access,
    issued,
  )
}

export async function getComplianceOperationsChangeReviewDetail(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  changeReviewId: string,
  signal?: AbortSignal,
): Promise<ComplianceOperationsChangeReviewDetailResponse> {
  if (!validId(changeReviewId)) {
    throw new Error(
      'A valid Change Review identifier is required.',
    )
  }

  const {
    issued,
    issuedKey,
    access,
  } =
    await authorizeRead(
      readScope,
      signal,
    )

  const response =
    await apiClient.get<unknown>(
      `/api/compliance-operations/targets/${encodeURIComponent(
        issued.target.kind,
      )}/${encodeURIComponent(
        issued.target.id,
      )}/change-reviews/${encodeURIComponent(
        changeReviewId,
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
    parseDetailResponse(
      response.data,
      access,
      issued,
    )

  if (
    parsed.overview.id.toLowerCase() !==
    changeReviewId.toLowerCase()
  ) {
    throw new Error(
      'Change Review detail identity does not match the requested record.',
    )
  }

  return parsed
}

export async function recordComplianceChangeReviewViewed(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  changeReviewId: string,
  category:
    ComplianceChangeReviewCategory,
  signal?: AbortSignal,
) {
  if (!validId(changeReviewId)) {
    throw new Error(
      'A valid Change Review identifier is required.',
    )
  }

  const {
    issued,
    issuedKey,
  } =
    await authorizeOrganizationMutation(
      readScope,
      P.changeReviewsView,
      category,
      signal,
    )

  const response =
    await apiClient.post<unknown>(
      `${organizationMutationBase(
        issued.target.id,
      )}/${encodeURIComponent(
        changeReviewId,
      )}/viewed`,
      undefined,
      {
        signal,
      },
    )

  assertLiveScope(
    readScope,
    issuedKey,
    signal,
  )

  return parseLifecycleResult(
    response.data,
  )
}

export async function approveComplianceChangeReview(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  request: Readonly<{
    changeReviewId: string
    categoryKey: ComplianceChangeReviewCategory
    expectedConcurrencyToken: string
    reason?: string | null
  }>,
  signal?: AbortSignal,
) {
  const {
    issued,
    issuedKey,
  } =
    await authorizeOrganizationMutation(
      readScope,
      P.changeReviewsApprove,
      request.categoryKey,
      signal,
    )

  const response =
    await apiClient.post<unknown>(
      `${organizationMutationBase(
        issued.target.id,
      )}/${encodeURIComponent(
        requiredId(
          request.changeReviewId,
          'changeReviewId',
        ),
      )}/approve`,
      {
        expectedConcurrencyToken:
          requiredId(
            request.expectedConcurrencyToken,
            'expectedConcurrencyToken',
          ),
        reason:
          normalizeReason(
            request.reason,
            false,
          ),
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

  return parseLifecycleResult(
    response.data,
  )
}

export async function declineComplianceChangeReview(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  request: Readonly<{
    changeReviewId: string
    categoryKey: ComplianceChangeReviewCategory
    expectedConcurrencyToken: string
    reason: string
    linkedWorkKind: 'Task' | 'Finding' | 'POAM'
    linkedWorkId: string
  }>,
  signal?: AbortSignal,
) {
  const {
    issued,
    issuedKey,
  } =
    await authorizeOrganizationMutation(
      readScope,
      P.changeReviewsDecline,
      request.categoryKey,
      signal,
    )

  const response =
    await apiClient.post<unknown>(
      `${organizationMutationBase(
        issued.target.id,
      )}/${encodeURIComponent(
        requiredId(
          request.changeReviewId,
          'changeReviewId',
        ),
      )}/decline`,
      {
        expectedConcurrencyToken:
          requiredId(
            request.expectedConcurrencyToken,
            'expectedConcurrencyToken',
          ),
        reason:
          normalizeReason(
            request.reason,
            true,
          ),
        linkedWorkKind:
          request.linkedWorkKind,
        linkedWorkId:
          requiredId(
            request.linkedWorkId,
            'linkedWorkId',
          ),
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

  return parseLifecycleResult(
    response.data,
  )
}

export async function resolveComplianceChangeReview(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  request: Readonly<{
    changeReviewId: string
    categoryKey: ComplianceChangeReviewCategory
    expectedConcurrencyToken: string
    reason?: string | null
  }>,
  signal?: AbortSignal,
) {
  const {
    issued,
    issuedKey,
  } =
    await authorizeOrganizationMutation(
      readScope,
      P.changeReviewsDecline,
      request.categoryKey,
      signal,
    )

  const response =
    await apiClient.post<unknown>(
      `${organizationMutationBase(
        issued.target.id,
      )}/${encodeURIComponent(
        requiredId(
          request.changeReviewId,
          'changeReviewId',
        ),
      )}/resolve`,
      {
        expectedConcurrencyToken:
          requiredId(
            request.expectedConcurrencyToken,
            'expectedConcurrencyToken',
          ),
        reason:
          normalizeReason(
            request.reason,
            false,
          ),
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

  return parseLifecycleResult(
    response.data,
  )
}

export async function associateComplianceChangeReviewRemediation(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  request: Readonly<{
    changeReviewId: string
    categoryKey: ComplianceChangeReviewCategory
    expectedConcurrencyToken: string
    linkedWorkKind: 'Task' | 'Finding' | 'POAM'
    linkedWorkId: string
  }>,
  signal?: AbortSignal,
) {
  const {
    issued,
    issuedKey,
  } =
    await authorizeOrganizationMutation(
      readScope,
      P.changeReviewsDecline,
      request.categoryKey,
      signal,
    )

  const response =
    await apiClient.put<unknown>(
      `${organizationMutationBase(
        issued.target.id,
      )}/${encodeURIComponent(
        requiredId(
          request.changeReviewId,
          'changeReviewId',
        ),
      )}/remediation`,
      {
        expectedConcurrencyToken:
          requiredId(
            request.expectedConcurrencyToken,
            'expectedConcurrencyToken',
          ),
        linkedWorkKind:
          request.linkedWorkKind,
        linkedWorkId:
          requiredId(
            request.linkedWorkId,
            'linkedWorkId',
          ),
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

  return parseLifecycleResult(
    response.data,
  )
}

export async function manageComplianceChangeReviewSupportCase(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  request: Readonly<{
    changeReviewId: string
    categoryKey: ComplianceChangeReviewCategory
    expectedConcurrencyToken: string
    supportCaseReference?: string | null
    supportCaseUrl?: string | null
  }>,
  signal?: AbortSignal,
) {
  const {
    issued,
    issuedKey,
  } =
    await authorizeOrganizationMutation(
      readScope,
      P.changeReviewsManageSupportCase,
      request.categoryKey,
      signal,
    )

  const response =
    await apiClient.put<unknown>(
      `${organizationMutationBase(
        issued.target.id,
      )}/${encodeURIComponent(
        requiredId(
          request.changeReviewId,
          'changeReviewId',
        ),
      )}/support-case`,
      {
        expectedConcurrencyToken:
          requiredId(
            request.expectedConcurrencyToken,
            'expectedConcurrencyToken',
          ),
        supportCaseReference:
          normalizeSupportText(
            request.supportCaseReference,
            500,
            'Support case reference',
          ),
        supportCaseUrl:
          normalizeSupportUrl(
            request.supportCaseUrl,
          ),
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

  return parseLifecycleResult(
    response.data,
  )
}

export async function bulkApproveComplianceChangeReviews(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  items:
    readonly ComplianceChangeReviewBulkApproveItem[],
  signal?: AbortSignal,
): Promise<ComplianceChangeReviewBulkApproveResult> {
  if (
    items.length <
      1 ||
    items.length >
      100
  ) {
    throw new Error(
      'Bulk approval requires between 1 and 100 Change Reviews.',
    )
  }

  const duplicate =
    items.find(
      (
        item,
        index,
      ) =>
        items.findIndex(
          candidate =>
            candidate
              .changeReviewId
              .toLowerCase() ===
            item
              .changeReviewId
              .toLowerCase(),
        ) !==
        index,
    )

  if (duplicate) {
    throw new Error(
      'Bulk approval cannot contain duplicate Change Reviews.',
    )
  }

  const {
    issued,
    issuedKey,
  } =
    readIssuedScope(
      readScope,
    )

  if (
    issued.target.kind !==
    'Organization'
  ) {
    throw new Error(
      'Bulk Change Review approval requires an Organization target.',
    )
  }

  const access =
    await getComplianceOperationsAccess(
      readScope,
      signal,
    )

  for (
    const item
    of items
  ) {
    if (
      !canComplianceSubject(
        access,
        issued,
        P.changeReviewsBulkApprove,
        item.categoryKey,
      )
    ) {
      throw new Error(
        'The active security context is not authorized to bulk-approve every selected Change Review.',
      )
    }
  }

  assertLiveScope(
    readScope,
    issuedKey,
    signal,
  )

  const response =
    await apiClient.post<unknown>(
      `${organizationMutationBase(
        issued.target.id,
      )}/bulk-approve`,
      {
        items:
          items.map(
            item => ({
              changeReviewId:
                requiredId(
                  item.changeReviewId,
                  'changeReviewId',
                ),
              expectedConcurrencyToken:
                requiredId(
                  item.expectedConcurrencyToken,
                  'expectedConcurrencyToken',
                ),
              reason:
                normalizeReason(
                  item.reason,
                  false,
                ),
            }),
          ),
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

  return parseBulkResult(
    response.data,
  )
}

export function complianceChangeReviewErrorMessage(
  error: unknown,
) {
  if (
    object(error) &&
    object(
      error.response,
    )
  ) {
    const status =
      error.response.status

    const data =
      object(
        error.response.data,
      )
        ? error.response.data
        : null

    const code =
      data &&
      typeof data.code ===
        'string'
        ? data.code
        : null

    const message =
      data &&
      typeof data.error ===
        'string'
        ? data.error
        : (
            data &&
            typeof data.title ===
              'string'
              ? data.title
              : null
          )

    if (
      status ===
        409 ||
      code ===
        'change-review.concurrency.stale' ||
      code ===
        'change-review.concurrency.conflict'
    ) {
      return 'This Change Review changed after it was loaded. Refresh the record before retrying.'
    }

    if (message) {
      return message
    }
  }

  return error instanceof
    Error
    ? error.message
    : 'The Change Review operation could not be completed.'
}
export type ComplianceOperationsRemediationCandidateKind =
  | 'Task'
  | 'Finding'
  | 'POAM'

export type ComplianceOperationsRemediationCandidate =
  Readonly<{
    kind: ComplianceOperationsRemediationCandidateKind
    id: string
    reference: string
    title: string
    status: string
    assessmentId: string | null
  }>

export type ComplianceOperationsRemediationCandidatesResponse =
  Readonly<{
    changeReviewId: string
    categoryKey: ComplianceChangeReviewCategory
    availableKinds:
      readonly ComplianceOperationsRemediationCandidateKind[]
    creatableKinds:
      readonly ComplianceOperationsRemediationCandidateKind[]
    items:
      readonly ComplianceOperationsRemediationCandidate[]
  }>

function remediationKind(
  value: unknown,
  field: string,
): ComplianceOperationsRemediationCandidateKind {
  const normalized =
    requiredString(
      value,
      field,
    )

  if (
    normalized !==
      'Task' &&
    normalized !==
      'Finding' &&
    normalized !==
      'POAM'
  ) {
    throw new Error(
      `Change Review response field '${field}' is invalid.`,
    )
  }

  return normalized
}

function parseRemediationCandidate(
  value: unknown,
): ComplianceOperationsRemediationCandidate {
  if (!object(value)) {
    throw new Error(
      'Change Review remediation candidate is invalid.',
    )
  }

  return {
    kind:
      remediationKind(
        value.kind,
        'kind',
      ),
    id:
      requiredId(
        value.id,
        'id',
      ),
    reference:
      requiredString(
        value.reference,
        'reference',
      ),
    title:
      requiredString(
        value.title,
        'title',
      ),
    status:
      requiredString(
        value.status,
        'status',
      ),
    assessmentId:
      optionalId(
        value.assessmentId,
        'assessmentId',
      ),
  }
}

function remediationCandidateCategory(
  value: unknown,
): ComplianceChangeReviewCategory {
  if (
    !isComplianceChangeReviewCategory(
      value,
    )
  ) {
    throw new Error(
      'Change Review remediation candidate category is invalid.',
    )
  }

  return value
}

function parseRemediationCandidatesResponse(
  value: unknown,
): ComplianceOperationsRemediationCandidatesResponse {
  if (
    !object(value) ||
    !Array.isArray(
      value.availableKinds,
    ) ||
    (
      value.creatableKinds !==
        undefined &&
      !Array.isArray(
        value.creatableKinds,
      )
    ) ||
    !Array.isArray(
      value.items,
    )
  ) {
    throw new Error(
      'Change Review remediation candidate response is invalid.',
    )
  }

  return {
    changeReviewId:
      requiredId(
        value.changeReviewId,
        'changeReviewId',
      ),
    categoryKey:
      remediationCandidateCategory(
        value.categoryKey,
      ),
    availableKinds:
      value.availableKinds.map(
        (
          item,
          index,
        ) =>
          remediationKind(
            item,
            `availableKinds[${index}]`,
          ),
      ),
    creatableKinds:
      Array.isArray(
        value.creatableKinds,
      )
        ? value.creatableKinds.map(
            (
              item,
              index,
            ) =>
              remediationKind(
                item,
                `creatableKinds[${index}]`,
              ),
          )
        : [],
    items:
      value.items.map(
        parseRemediationCandidate,
      ),
  }
}

export type ComplianceOperationsRemediationCreationOptionKind =
  | 'Assessment'
  | 'User'
  | 'ResourceRole'

export type ComplianceOperationsRemediationCreationOption =
  Readonly<{
    kind:
      ComplianceOperationsRemediationCreationOptionKind
    id: string
    displayName: string
    detail: string | null
    organizationId: string | null
    organizationName: string | null
  }>

export type ComplianceOperationsRemediationCreationOptionsResponse =
  Readonly<{
    changeReviewId: string
    categoryKey: ComplianceChangeReviewCategory
    optionKind:
      ComplianceOperationsRemediationCreationOptionKind
    creatableKinds:
      readonly ComplianceOperationsRemediationCandidateKind[]
    items:
      readonly ComplianceOperationsRemediationCreationOption[]
  }>

function remediationCreationOptionKind(
  value: unknown,
  field: string,
): ComplianceOperationsRemediationCreationOptionKind {
  const normalized =
    requiredString(
      value,
      field,
    )

  if (
    normalized !==
      'Assessment' &&
    normalized !==
      'User' &&
    normalized !==
      'ResourceRole'
  ) {
    throw new Error(
      `Change Review response field '${field}' is invalid.`,
    )
  }

  return normalized
}

function optionalRemediationCreationText(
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

  if (
    typeof value !==
      'string'
  ) {
    throw new Error(
      `Change Review response field '${field}' is invalid.`,
    )
  }

  const normalized =
    value.trim()

  return normalized ||
    null
}

function parseRemediationCreationOption(
  value: unknown,
): ComplianceOperationsRemediationCreationOption {
  if (!object(value)) {
    throw new Error(
      'Change Review remediation creation option is invalid.',
    )
  }

  return {
    kind:
      remediationCreationOptionKind(
        value.kind,
        'kind',
      ),
    id:
      requiredId(
        value.id,
        'id',
      ),
    displayName:
      requiredString(
        value.displayName,
        'displayName',
      ),
    detail:
      optionalRemediationCreationText(
        value.detail,
        'detail',
      ),
    organizationId:
      optionalId(
        value.organizationId,
        'organizationId',
      ),
    organizationName:
      optionalRemediationCreationText(
        value.organizationName,
        'organizationName',
      ),
  }
}

function parseRemediationCreationOptionsResponse(
  value: unknown,
): ComplianceOperationsRemediationCreationOptionsResponse {
  if (
    !object(value) ||
    !Array.isArray(
      value.creatableKinds,
    ) ||
    !Array.isArray(
      value.items,
    )
  ) {
    throw new Error(
      'Change Review remediation creation options response is invalid.',
    )
  }

  return {
    changeReviewId:
      requiredId(
        value.changeReviewId,
        'changeReviewId',
      ),
    categoryKey:
      remediationCandidateCategory(
        value.categoryKey,
      ),
    optionKind:
      remediationCreationOptionKind(
        value.optionKind,
        'optionKind',
      ),
    creatableKinds:
      value.creatableKinds.map(
        (
          item,
          index,
        ) =>
          remediationKind(
            item,
            `creatableKinds[${index}]`,
          ),
      ),
    items:
      value.items.map(
        parseRemediationCreationOption,
      ),
  }
}

export async function
  listComplianceChangeReviewRemediationCreationOptions(
    readScope:
      () =>
        ComplianceRequestScope
        | null,
    request: Readonly<{
      changeReviewId: string
      categoryKey: ComplianceChangeReviewCategory
      optionKind:
        ComplianceOperationsRemediationCreationOptionKind
      search?: string
      take?: number
    }>,
    signal?: AbortSignal,
  ) {
    const {
      issued,
      issuedKey,
    } =
      await authorizeOrganizationMutation(
        readScope,
        P.changeReviewsDecline,
        request.categoryKey,
        signal,
      )

    const params =
      new URLSearchParams()

    params.set(
      'optionKind',
      remediationCreationOptionKind(
        request.optionKind,
        'optionKind',
      ),
    )

    const search =
      request.search?.trim()

    if (search) {
      params.set(
        'search',
        search.slice(
          0,
          200,
        ),
      )
    }

    const take =
      Math.max(
        1,
        Math.min(
          50,
          request.take ??
            25,
        ),
      )

    params.set(
      'take',
      String(
        take,
      ),
    )

    const response =
      await apiClient.get<unknown>(
        `${organizationMutationBase(
          issued.target.id,
        )}/${encodeURIComponent(
          requiredId(
            request.changeReviewId,
            'changeReviewId',
          ),
        )}/remediation-creation-options?${params.toString()}`,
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
      parseRemediationCreationOptionsResponse(
        response.data,
      )

    if (
      parsed.changeReviewId !==
        request.changeReviewId ||
      parsed.categoryKey !==
        request.categoryKey ||
      parsed.optionKind !==
        request.optionKind
    ) {
      throw new Error(
        'Change Review remediation creation options do not match the requested record or selector kind.',
      )
    }

    return parsed
  }
export type ComplianceOperationsChangeReviewTaskCreationInput =
  Readonly<{
    title: string
    description?: string | null
    priority?:
      | 'Low'
      | 'Normal'
      | 'High'
      | 'Critical'
      | null
    ownerUserId?: string | null
    ownerResourceRoleDefinitionId?: string | null
    startAtUtc?: string | null
    dueAtUtc?: string | null
  }>

export type ComplianceOperationsChangeReviewFindingCreationInput =
  Readonly<{
    assessmentId: string
    title: string
    statement: string
    findingTypeKey?: string | null
    impact?: string | null
    recommendation?: string | null
    severityKey?: string | null
  }>

export type ComplianceOperationsChangeReviewPoamCreationInput =
  Readonly<{
    assessmentId: string
    title: string
    deficiency: string
    remediationPlan: string
    responsibleUserId?: string | null
    responsibleParty?: string | null
    targetCompletionDateUtc?: string | null
  }>

export type ComplianceOperationsChangeReviewCreateRemediationRequest =
  Readonly<{
    changeReviewId: string
    categoryKey: ComplianceChangeReviewCategory
    expectedConcurrencyToken: string
    reason: string
    remediationKind:
      ComplianceOperationsRemediationCandidateKind
    task?:
      ComplianceOperationsChangeReviewTaskCreationInput
      | null
    finding?:
      ComplianceOperationsChangeReviewFindingCreationInput
      | null
    poam?:
      ComplianceOperationsChangeReviewPoamCreationInput
      | null
  }>

export async function
  createComplianceChangeReviewRemediationAndDecline(
    readScope:
      () =>
        ComplianceRequestScope
        | null,
    request:
      ComplianceOperationsChangeReviewCreateRemediationRequest,
    signal?: AbortSignal,
  ) {
    const {
      issued,
      issuedKey,
    } =
      await authorizeOrganizationMutation(
        readScope,
        P.changeReviewsDecline,
        request.categoryKey,
        signal,
      )

    const remediationKindValue =
      remediationKind(
        request.remediationKind,
        'remediationKind',
      )

    const response =
      await apiClient.post<unknown>(
        `${organizationMutationBase(
          issued.target.id,
        )}/${encodeURIComponent(
          requiredId(
            request.changeReviewId,
            'changeReviewId',
          ),
        )}/decline/create-remediation`,
        {
          expectedConcurrencyToken:
            requiredId(
              request.expectedConcurrencyToken,
              'expectedConcurrencyToken',
            ),
          reason:
            normalizeReason(
              request.reason,
              true,
            ),
          remediationKind:
            remediationKindValue,
          task:
            request.task ??
            null,
          finding:
            request.finding ??
            null,
          poam:
            request.poam ??
            null,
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

    return response.data
  }
export async function
  listComplianceChangeReviewRemediationCandidates(
    readScope:
      () =>
        ComplianceRequestScope
        | null,
    request: Readonly<{
      changeReviewId: string
      categoryKey: ComplianceChangeReviewCategory
      search?: string
      take?: number
    }>,
    signal?: AbortSignal,
  ) {
    const {
      issued,
      issuedKey,
    } =
      await authorizeOrganizationMutation(
        readScope,
        P.changeReviewsDecline,
        request.categoryKey,
        signal,
      )

    const params =
      new URLSearchParams()

    const search =
      request.search?.trim()

    if (search) {
      if (
        search.length >
        200
      ) {
        throw new Error(
          'Remediation candidate search cannot exceed 200 characters.',
        )
      }

      params.set(
        'search',
        search,
      )
    }

    const take =
      request.take ??
      25

    if (
      !Number.isInteger(
        take,
      ) ||
      take < 1 ||
      take > 50
    ) {
      throw new Error(
        'Remediation candidate take must be between 1 and 50.',
      )
    }

    params.set(
      'take',
      String(
        take,
      ),
    )

    const response =
      await apiClient.get<unknown>(
        `${organizationMutationBase(
          issued.target.id,
        )}/${encodeURIComponent(
          requiredId(
            request.changeReviewId,
            'changeReviewId',
          ),
        )}/remediation-candidates?${params.toString()}`,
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
      parseRemediationCandidatesResponse(
        response.data,
      )

    if (
      parsed.changeReviewId !==
      request.changeReviewId
    ) {
      throw new Error(
        'Change Review remediation candidate response does not match the requested review.',
      )
    }

    return parsed
  }