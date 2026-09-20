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
  buildComplianceScheduledReviewApiQuery,
  type ComplianceScheduledReviewQueryState,
  type ComplianceScheduledReviewStatus,
} from '../../features/compliance/models/complianceOperationsScheduledReviewWorkspaceModel'

type JsonObject =
  Record<string, unknown>

export type ComplianceOperationsScheduledReviewUserReference =
  Readonly<{
    visible: boolean
    userId: string | null
    displayName: string | null
    userPrincipalName: string | null
  }>

export type ComplianceOperationsScheduledReviewLinkedWork =
  Readonly<{
    kind: 'Task' | 'Finding' | 'POAM'
    id: string
  }>

export type ComplianceOperationsScheduledReviewRemediationCandidateKind =
  | 'Task'
  | 'Finding'
  | 'POAM'

export type ComplianceOperationsScheduledReviewRemediationCandidate =
  Readonly<{
    kind: ComplianceOperationsScheduledReviewRemediationCandidateKind
    id: string
    reference: string
    title: string
    status: string
    assessmentId: string | null
  }>

export type ComplianceOperationsScheduledReviewRemediationCandidatesResponse =
  Readonly<{
    scheduledReviewId: string
    scheduledReviewItemId: string
    scopeKey: string
    availableKinds:
      readonly ComplianceOperationsScheduledReviewRemediationCandidateKind[]
    items:
      readonly ComplianceOperationsScheduledReviewRemediationCandidate[]
  }>

export type ComplianceOperationsScheduledReviewCapabilities =
  Readonly<{
    canExport: boolean
    canExecute: boolean
    canBulkApprove: boolean
    canAttest: boolean
  }>

export type ComplianceOperationsScheduledReviewsSummary =
  Readonly<{
    total: number
    pending: number
    inProgress: number
    completed: number
    cancelled: number
    overdue: number
    assignedToCurrentUser: number
  }>

export type ComplianceOperationsScheduledReviewListItem =
  Readonly<{
    id: string
    friendlyNumber: string
    title: string
    scopeKey: string
    responsibilityArea: string
    status: ComplianceScheduledReviewStatus
    assignedReviewer: ComplianceOperationsScheduledReviewUserReference
    assignedToCurrentUser: boolean
    scheduledForUtc: string
    dueAtUtc: string
    generatedAtUtc: string
    pendingItemCount: number
    approvedItemCount: number
    exceptionItemCount: number
    attestedAtUtc: string | null
    updatedAtUtc: string
    concurrencyToken: string
    capabilities: ComplianceOperationsScheduledReviewCapabilities
  }>

export type ComplianceOperationsScheduledReviewsListResponse =
  Readonly<{
    summary: ComplianceOperationsScheduledReviewsSummary
    items: readonly ComplianceOperationsScheduledReviewListItem[]
    page: number
    pageSize: number
    totalCount: number
    sort: string
    direction: 'asc' | 'desc'
  }>

export type ComplianceOperationsScheduledReviewRecipient =
  Readonly<{
    id: string
    principalKind: string
    principalOrganizationId: string
    principalId: string | null
    resolutionSource: string
    createdAtUtc: string
  }>

export type ComplianceOperationsScheduledReviewItem =
  Readonly<{
    id: string
    scopeKey: string
    subjectKind: string
    subjectObjectId: string
    sourceVersion: number
    sourceConcurrencyToken: string
    snapshotSchemaVersion: number
    snapshotFingerprint: string
    snapshotJson: string
    disposition: 'Pending' | 'Approved' | 'Exception'
    dispositionReason: string | null
    dispositionDetailsJson: string | null
    linkedWork: ComplianceOperationsScheduledReviewLinkedWork | null
    dispositionActor: ComplianceOperationsScheduledReviewUserReference
    actorOrganizationId: string | null
    accessPath: string | null
    designation: string | null
    accessGrantId: string | null
    dispositionAtUtc: string | null
    concurrencyToken: string
    createdAtUtc: string
    updatedAtUtc: string
  }>

export type ComplianceOperationsScheduledReviewEvent =
  Readonly<{
    id: string
    scheduledReviewItemId: string | null
    eventType: string
    actorUser: ComplianceOperationsScheduledReviewUserReference
    actorOrganizationId: string | null
    accessPath: string | null
    designation: string | null
    accessGrantId: string | null
    reason: string | null
    detailsJson: string
    occurredAtUtc: string
  }>

export type ComplianceOperationsScheduledReviewDetailResponse =
  Readonly<{
    overview: ComplianceOperationsScheduledReviewListItem
    reviewScheduleId: string
    scheduleVersionId: string
    reviewTemplateId: string | null
    templateVersionId: string | null
    occurrenceKey: string
    reminderOffsetsDaysJson: string
    escalateDaysPastDue: number | null
    startedAtUtc: string | null
    completedAtUtc: string | null
    attestationActor: ComplianceOperationsScheduledReviewUserReference
    attestedActorOrganizationId: string | null
    attestedAccessPath: string | null
    attestedDesignation: string | null
    attestedAccessGrantId: string | null
    attestedAtUtc: string | null
    attestationSnapshotSchemaVersion: number | null
    attestationSnapshotFingerprint: string | null
    attestationJson: string | null
    recipients: readonly ComplianceOperationsScheduledReviewRecipient[]
    items: readonly ComplianceOperationsScheduledReviewItem[]
    events: readonly ComplianceOperationsScheduledReviewEvent[]
  }>

export type ComplianceOperationsScheduledReviewDispositionResult =
  Readonly<{
    scheduledReviewId: string
    scheduledReviewItemId: string
    reviewStatus: ComplianceScheduledReviewStatus
    disposition: 'Approved' | 'Exception'
    dispositionReason: string | null
    linkedWorkKind: string | null
    linkedWorkId: string | null
    reviewConcurrencyToken: string
    itemConcurrencyToken: string
    updatedAtUtc: string
  }>

export type ComplianceOperationsScheduledReviewBulkItemResult =
  Readonly<{
    scheduledReviewItemId: string
    succeeded: boolean
    item: ComplianceOperationsScheduledReviewDispositionResult | null
    errorStatusCode: number | null
    errorCode: string | null
    error: string | null
  }>

export type ComplianceOperationsScheduledReviewBulkResult =
  Readonly<{
    requestedCount: number
    succeededCount: number
    failedCount: number
    reviewConcurrencyToken: string
    items: readonly ComplianceOperationsScheduledReviewBulkItemResult[]
  }>

export type ComplianceOperationsScheduledReviewAttestationResult =
  Readonly<{
    scheduledReviewId: string
    friendlyNumber: string
    status: ComplianceScheduledReviewStatus
    pendingCount: number
    approvedCount: number
    exceptionCount: number
    snapshotSchemaVersion: number
    snapshotFingerprint: string
    attestedAtUtc: string
    concurrencyToken: string
  }>

const guid =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i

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

function requiredId(
  value: unknown,
  field: string,
) {
  if (!validId(value)) {
    throw new Error(
      `Scheduled Review response field '${field}' is invalid.`,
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
      `Scheduled Review response field '${field}' is invalid.`,
    )
  }

  return value
}

function optionalString(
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

  return requiredString(
    value,
    field,
  )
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
      `Scheduled Review response field '${field}' is invalid.`,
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
      `Scheduled Review response field '${field}' is invalid.`,
    )
  }

  return value
}

function optionalInteger(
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

  return requiredInteger(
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
    Number.isNaN(
      Date.parse(
        parsed,
      ),
    )
  ) {
    throw new Error(
      `Scheduled Review response field '${field}' is invalid.`,
    )
  }

  return parsed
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

  return requiredDate(
    value,
    field,
  )
}

function scheduledStatus(
  value: unknown,
): ComplianceScheduledReviewStatus {
  if (
    value !==
      'Pending' &&
    value !==
      'InProgress' &&
    value !==
      'Completed' &&
    value !==
      'Cancelled'
  ) {
    throw new Error(
      'Scheduled Review status is invalid.',
    )
  }

  return value
}

function itemDisposition(
  value: unknown,
) {
  if (
    value !==
      'Pending' &&
    value !==
      'Approved' &&
    value !==
      'Exception'
  ) {
    throw new Error(
      'Scheduled Review item disposition is invalid.',
    )
  }

  return value
}

function parseUserReference(
  value: unknown,
): ComplianceOperationsScheduledReviewUserReference {
  if (!object(value)) {
    throw new Error(
      'Scheduled Review user reference is invalid.',
    )
  }

  const result = {
    visible:
      requiredBoolean(
        value.visible,
        'user.visible',
      ),

    userId:
      optionalId(
        value.userId,
        'user.userId',
      ),

    displayName:
      optionalString(
        value.displayName,
        'user.displayName',
      ),

    userPrincipalName:
      optionalString(
        value.userPrincipalName,
        'user.userPrincipalName',
      ),
  }

  if (
    !result.visible &&
    (
      result.userId !==
        null ||
      result.displayName !==
        null ||
      result.userPrincipalName !==
        null
    )
  ) {
    throw new Error(
      'Restricted Scheduled Review user identity was unexpectedly disclosed.',
    )
  }

  return result
}

function parseLinkedWork(
  value: unknown,
): ComplianceOperationsScheduledReviewLinkedWork | null {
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
      'Scheduled Review linked work reference is invalid.',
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
      'Scheduled Review linked work kind is invalid.',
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

function remediationCandidateKind(
  value: unknown,
  field: string,
): ComplianceOperationsScheduledReviewRemediationCandidateKind {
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
      `Scheduled Review remediation field '${field}' is invalid.`,
    )
  }

  return normalized
}

function parseRemediationCandidate(
  value: unknown,
): ComplianceOperationsScheduledReviewRemediationCandidate {
  if (!object(value)) {
    throw new Error(
      'Scheduled Review remediation candidate is invalid.',
    )
  }

  return {
    kind:
      remediationCandidateKind(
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

function parseRemediationCandidatesResponse(
  value: unknown,
): ComplianceOperationsScheduledReviewRemediationCandidatesResponse {
  if (
    !object(value) ||
    !Array.isArray(
      value.availableKinds,
    ) ||
    !Array.isArray(
      value.items,
    )
  ) {
    throw new Error(
      'Scheduled Review remediation candidate response is invalid.',
    )
  }

  return {
    scheduledReviewId:
      requiredId(
        value.scheduledReviewId,
        'scheduledReviewId',
      ),

    scheduledReviewItemId:
      requiredId(
        value.scheduledReviewItemId,
        'scheduledReviewItemId',
      ),

    scopeKey:
      requiredString(
        value.scopeKey,
        'scopeKey',
      ),

    availableKinds:
      value.availableKinds.map(
        (
          item,
          index,
        ) =>
          remediationCandidateKind(
            item,
            `availableKinds[${index}]`,
          ),
      ),

    items:
      value.items.map(
        parseRemediationCandidate,
      ),
  }
}

function normalizeRemediationPair(
  disposition:
    'Approved'
    | 'Exception',
  linkedWorkKind:
    ComplianceOperationsScheduledReviewRemediationCandidateKind
    | null
    | undefined,
  linkedWorkId:
    string
    | null
    | undefined,
) {
  const hasKind =
    linkedWorkKind !==
      null &&
    linkedWorkKind !==
      undefined

  const hasId =
    linkedWorkId !==
      null &&
    linkedWorkId !==
      undefined &&
    linkedWorkId.trim().length >
      0

  if (
    disposition ===
      'Approved'
  ) {
    if (
      hasKind ||
      hasId
    ) {
      throw new Error(
        'Approved Scheduled Review items cannot carry Exception remediation.',
      )
    }

    return {
      kind:
        null,

      id:
        null,
    }
  }

  if (
    !hasKind &&
    !hasId
  ) {
    return {
      kind:
        null,

      id:
        null,
    }
  }

  if (
    !hasKind ||
    !hasId
  ) {
    throw new Error(
      'Exception remediation requires both a remediation type and record.',
    )
  }

  return {
    kind:
      remediationCandidateKind(
        linkedWorkKind,
        'linkedWorkKind',
      ),

    id:
      requiredId(
        linkedWorkId,
        'linkedWorkId',
      ),
  }
}

function parseCapabilities(
  value: unknown,
  access:
    ComplianceAccess,
  scope:
    ComplianceRequestScope,
  scopeKey: string,
): ComplianceOperationsScheduledReviewCapabilities {
  if (!object(value)) {
    throw new Error(
      'Scheduled Review capabilities are invalid.',
    )
  }

  const server = {
    canExport:
      requiredBoolean(
        value.canExport,
        'capabilities.canExport',
      ),

    canExecute:
      requiredBoolean(
        value.canExecute,
        'capabilities.canExecute',
      ),

    canBulkApprove:
      requiredBoolean(
        value.canBulkApprove,
        'capabilities.canBulkApprove',
      ),

    canAttest:
      requiredBoolean(
        value.canAttest,
        'capabilities.canAttest',
      ),
  }

  return {
    canExport:
      server.canExport &&
      canComplianceSubject(
        access,
        scope,
        P.scheduledReviewsExport,
        scopeKey,
      ),

    canExecute:
      server.canExecute &&
      canComplianceSubject(
        access,
        scope,
        P.scheduledReviewsExecute,
        scopeKey,
      ),

    canBulkApprove:
      server.canBulkApprove &&
      canComplianceSubject(
        access,
        scope,
        P.scheduledReviewsBulkApprove,
        scopeKey,
      ),

    canAttest:
      server.canAttest &&
      canComplianceSubject(
        access,
        scope,
        P.scheduledReviewsAttest,
        scopeKey,
      ),
  }
}

function parseListItem(
  value: unknown,
  access:
    ComplianceAccess,
  scope:
    ComplianceRequestScope,
): ComplianceOperationsScheduledReviewListItem {
  if (!object(value)) {
    throw new Error(
      'Scheduled Review list item is invalid.',
    )
  }

  const scopeKey =
    requiredString(
      value.scopeKey,
      'scopeKey',
    )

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

    title:
      requiredString(
        value.title,
        'title',
      ),

    scopeKey,

    responsibilityArea:
      requiredString(
        value.responsibilityArea,
        'responsibilityArea',
      ),

    status:
      scheduledStatus(
        value.status,
      ),

    assignedReviewer:
      parseUserReference(
        value.assignedReviewer,
      ),

    assignedToCurrentUser:
      requiredBoolean(
        value.assignedToCurrentUser,
        'assignedToCurrentUser',
      ),

    scheduledForUtc:
      requiredDate(
        value.scheduledForUtc,
        'scheduledForUtc',
      ),

    dueAtUtc:
      requiredDate(
        value.dueAtUtc,
        'dueAtUtc',
      ),

    generatedAtUtc:
      requiredDate(
        value.generatedAtUtc,
        'generatedAtUtc',
      ),

    pendingItemCount:
      requiredInteger(
        value.pendingItemCount,
        'pendingItemCount',
      ),

    approvedItemCount:
      requiredInteger(
        value.approvedItemCount,
        'approvedItemCount',
      ),

    exceptionItemCount:
      requiredInteger(
        value.exceptionItemCount,
        'exceptionItemCount',
      ),

    attestedAtUtc:
      optionalDate(
        value.attestedAtUtc,
        'attestedAtUtc',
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

    capabilities:
      parseCapabilities(
        value.capabilities,
        access,
        scope,
        scopeKey,
      ),
  }
}

function parseSummary(
  value: unknown,
): ComplianceOperationsScheduledReviewsSummary {
  if (!object(value)) {
    throw new Error(
      'Scheduled Review summary is invalid.',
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

    inProgress:
      requiredInteger(
        value.inProgress,
        'summary.inProgress',
      ),

    completed:
      requiredInteger(
        value.completed,
        'summary.completed',
      ),

    cancelled:
      requiredInteger(
        value.cancelled,
        'summary.cancelled',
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
): ComplianceOperationsScheduledReviewsListResponse {
  if (
    !object(value) ||
    !Array.isArray(
      value.items,
    )
  ) {
    throw new Error(
      'Scheduled Review list response is invalid.',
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
      'Scheduled Review sort direction is invalid.',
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

function parseRecipient(
  value: unknown,
): ComplianceOperationsScheduledReviewRecipient {
  if (!object(value)) {
    throw new Error(
      'Scheduled Review recipient is invalid.',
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

    principalOrganizationId:
      requiredId(
        value.principalOrganizationId,
        'recipient.principalOrganizationId',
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

function parseItem(
  value: unknown,
): ComplianceOperationsScheduledReviewItem {
  if (!object(value)) {
    throw new Error(
      'Scheduled Review item is invalid.',
    )
  }

  return {
    id:
      requiredId(
        value.id,
        'item.id',
      ),

    scopeKey:
      requiredString(
        value.scopeKey,
        'item.scopeKey',
      ),

    subjectKind:
      requiredString(
        value.subjectKind,
        'item.subjectKind',
      ),

    subjectObjectId:
      requiredId(
        value.subjectObjectId,
        'item.subjectObjectId',
      ),

    sourceVersion:
      requiredInteger(
        value.sourceVersion,
        'item.sourceVersion',
      ),

    sourceConcurrencyToken:
      requiredId(
        value.sourceConcurrencyToken,
        'item.sourceConcurrencyToken',
      ),

    snapshotSchemaVersion:
      requiredInteger(
        value.snapshotSchemaVersion,
        'item.snapshotSchemaVersion',
      ),

    snapshotFingerprint:
      requiredString(
        value.snapshotFingerprint,
        'item.snapshotFingerprint',
      ),

    snapshotJson:
      requiredString(
        value.snapshotJson,
        'item.snapshotJson',
      ),

    disposition:
      itemDisposition(
        value.disposition,
      ),

    dispositionReason:
      optionalString(
        value.dispositionReason,
        'item.dispositionReason',
      ),

    dispositionDetailsJson:
      optionalString(
        value.dispositionDetailsJson,
        'item.dispositionDetailsJson',
      ),

    linkedWork:
      parseLinkedWork(
        value.linkedWork,
      ),

    dispositionActor:
      parseUserReference(
        value.dispositionActor,
      ),

    actorOrganizationId:
      optionalId(
        value.actorOrganizationId,
        'item.actorOrganizationId',
      ),

    accessPath:
      optionalString(
        value.accessPath,
        'item.accessPath',
      ),

    designation:
      optionalString(
        value.designation,
        'item.designation',
      ),

    accessGrantId:
      optionalId(
        value.accessGrantId,
        'item.accessGrantId',
      ),

    dispositionAtUtc:
      optionalDate(
        value.dispositionAtUtc,
        'item.dispositionAtUtc',
      ),

    concurrencyToken:
      requiredId(
        value.concurrencyToken,
        'item.concurrencyToken',
      ),

    createdAtUtc:
      requiredDate(
        value.createdAtUtc,
        'item.createdAtUtc',
      ),

    updatedAtUtc:
      requiredDate(
        value.updatedAtUtc,
        'item.updatedAtUtc',
      ),
  }
}

function parseEvent(
  value: unknown,
): ComplianceOperationsScheduledReviewEvent {
  if (!object(value)) {
    throw new Error(
      'Scheduled Review event is invalid.',
    )
  }

  return {
    id:
      requiredId(
        value.id,
        'event.id',
      ),

    scheduledReviewItemId:
      optionalId(
        value.scheduledReviewItemId,
        'event.scheduledReviewItemId',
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
      requiredString(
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
): ComplianceOperationsScheduledReviewDetailResponse {
  if (
    !object(value) ||
    !Array.isArray(
      value.recipients,
    ) ||
    !Array.isArray(
      value.items,
    ) ||
    !Array.isArray(
      value.events,
    )
  ) {
    throw new Error(
      'Scheduled Review detail response is invalid.',
    )
  }

  return {
    overview:
      parseListItem(
        value.overview,
        access,
        scope,
      ),

    reviewScheduleId:
      requiredId(
        value.reviewScheduleId,
        'reviewScheduleId',
      ),

    scheduleVersionId:
      requiredId(
        value.scheduleVersionId,
        'scheduleVersionId',
      ),

    reviewTemplateId:
      optionalId(
        value.reviewTemplateId,
        'reviewTemplateId',
      ),

    templateVersionId:
      optionalId(
        value.templateVersionId,
        'templateVersionId',
      ),

    occurrenceKey:
      requiredString(
        value.occurrenceKey,
        'occurrenceKey',
      ),

    reminderOffsetsDaysJson:
      requiredString(
        value.reminderOffsetsDaysJson,
        'reminderOffsetsDaysJson',
      ),

    escalateDaysPastDue:
      optionalInteger(
        value.escalateDaysPastDue,
        'escalateDaysPastDue',
      ),

    startedAtUtc:
      optionalDate(
        value.startedAtUtc,
        'startedAtUtc',
      ),

    completedAtUtc:
      optionalDate(
        value.completedAtUtc,
        'completedAtUtc',
      ),

    attestationActor:
      parseUserReference(
        value.attestationActor,
      ),

    attestedActorOrganizationId:
      optionalId(
        value.attestedActorOrganizationId,
        'attestedActorOrganizationId',
      ),

    attestedAccessPath:
      optionalString(
        value.attestedAccessPath,
        'attestedAccessPath',
      ),

    attestedDesignation:
      optionalString(
        value.attestedDesignation,
        'attestedDesignation',
      ),

    attestedAccessGrantId:
      optionalId(
        value.attestedAccessGrantId,
        'attestedAccessGrantId',
      ),

    attestedAtUtc:
      optionalDate(
        value.attestedAtUtc,
        'attestedAtUtc',
      ),

    attestationSnapshotSchemaVersion:
      optionalInteger(
        value.attestationSnapshotSchemaVersion,
        'attestationSnapshotSchemaVersion',
      ),

    attestationSnapshotFingerprint:
      optionalString(
        value.attestationSnapshotFingerprint,
        'attestationSnapshotFingerprint',
      ),

    attestationJson:
      optionalString(
        value.attestationJson,
        'attestationJson',
      ),

    recipients:
      value.recipients.map(
        parseRecipient,
      ),

    items:
      value.items.map(
        parseItem,
      ),

    events:
      value.events.map(
        parseEvent,
      ),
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
      'Compliance Operations workspace changed while Scheduled Review data was loading.',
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
      P.scheduledReviewsView,
    )
  ) {
    throw new Error(
      'Scheduled Review view permission is required.',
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
  scopeKey: string,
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
      'This governed Scheduled Review action requires an Organization target.',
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
      scopeKey,
    )
  ) {
    throw new Error(
      'The active security context is not authorized to certify this Scheduled Review subject.',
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
  )}/compliance-operations/scheduled-reviews`
}

function normalizeReason(
  value: string | null | undefined,
  required: boolean,
) {
  const normalized =
    value?.trim() ??
    ''

  if (
    required &&
    normalized.length ===
      0
  ) {
    throw new Error(
      'A reason is required for an Exception disposition.',
    )
  }

  if (
    normalized.length >
    4000
  ) {
    throw new Error(
      'Scheduled Review reason cannot exceed 4000 characters.',
    )
  }

  return normalized.length >
    0
    ? normalized
    : null
}

function parseDispositionResult(
  value: unknown,
): ComplianceOperationsScheduledReviewDispositionResult {
  if (!object(value)) {
    throw new Error(
      'Scheduled Review disposition response is invalid.',
    )
  }

  const disposition =
    itemDisposition(
      value.disposition,
    )

  if (
    disposition ===
    'Pending'
  ) {
    throw new Error(
      'Scheduled Review disposition response cannot remain pending.',
    )
  }

  return {
    scheduledReviewId:
      requiredId(
        value.scheduledReviewId,
        'scheduledReviewId',
      ),

    scheduledReviewItemId:
      requiredId(
        value.scheduledReviewItemId,
        'scheduledReviewItemId',
      ),

    reviewStatus:
      scheduledStatus(
        value.reviewStatus,
      ),

    disposition,

    dispositionReason:
      optionalString(
        value.dispositionReason,
        'dispositionReason',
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

    reviewConcurrencyToken:
      requiredId(
        value.reviewConcurrencyToken,
        'reviewConcurrencyToken',
      ),

    itemConcurrencyToken:
      requiredId(
        value.itemConcurrencyToken,
        'itemConcurrencyToken',
      ),

    updatedAtUtc:
      requiredDate(
        value.updatedAtUtc,
        'updatedAtUtc',
      ),
  }
}

function parseBulkResult(
  value: unknown,
): ComplianceOperationsScheduledReviewBulkResult {
  if (
    !object(value) ||
    !Array.isArray(
      value.items,
    )
  ) {
    throw new Error(
      'Scheduled Review bulk response is invalid.',
    )
  }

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

    reviewConcurrencyToken:
      requiredId(
        value.reviewConcurrencyToken,
        'reviewConcurrencyToken',
      ),

    items:
      value.items.map(
        item => {
          if (!object(item)) {
            throw new Error(
              'Scheduled Review bulk item response is invalid.',
            )
          }

          return {
            scheduledReviewItemId:
              requiredId(
                item.scheduledReviewItemId,
                'bulkItem.scheduledReviewItemId',
              ),

            succeeded:
              requiredBoolean(
                item.succeeded,
                'bulkItem.succeeded',
              ),

            item:
              item.item ===
                null
                ? null
                : parseDispositionResult(
                    item.item,
                  ),

            errorStatusCode:
              optionalInteger(
                item.errorStatusCode,
                'bulkItem.errorStatusCode',
              ),

            errorCode:
              optionalString(
                item.errorCode,
                'bulkItem.errorCode',
              ),

            error:
              optionalString(
                item.error,
                'bulkItem.error',
              ),
          }
        },
      ),
  }
}

function parseAttestationResult(
  value: unknown,
): ComplianceOperationsScheduledReviewAttestationResult {
  if (!object(value)) {
    throw new Error(
      'Scheduled Review attestation response is invalid.',
    )
  }

  return {
    scheduledReviewId:
      requiredId(
        value.scheduledReviewId,
        'scheduledReviewId',
      ),

    friendlyNumber:
      requiredString(
        value.friendlyNumber,
        'friendlyNumber',
      ),

    status:
      scheduledStatus(
        value.status,
      ),

    pendingCount:
      requiredInteger(
        value.pendingCount,
        'pendingCount',
      ),

    approvedCount:
      requiredInteger(
        value.approvedCount,
        'approvedCount',
      ),

    exceptionCount:
      requiredInteger(
        value.exceptionCount,
        'exceptionCount',
      ),

    snapshotSchemaVersion:
      requiredInteger(
        value.snapshotSchemaVersion,
        'snapshotSchemaVersion',
      ),

    snapshotFingerprint:
      requiredString(
        value.snapshotFingerprint,
        'snapshotFingerprint',
      ),

    attestedAtUtc:
      requiredDate(
        value.attestedAtUtc,
        'attestedAtUtc',
      ),

    concurrencyToken:
      requiredId(
        value.concurrencyToken,
        'concurrencyToken',
      ),
  }
}

export async function listComplianceScheduledReviewRemediationCandidates(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  request: Readonly<{
    scheduledReviewId: string
    scheduledReviewItemId: string
    scopeKey: string
    search?: string
    take?: number
  }>,
  signal?: AbortSignal,
): Promise<ComplianceOperationsScheduledReviewRemediationCandidatesResponse> {
  const {
    issued,
    issuedKey,
  } =
    await authorizeOrganizationMutation(
      readScope,
      P.scheduledReviewsExecute,
      request.scopeKey,
      signal,
    )

  const params =
    new URLSearchParams()

  const search =
    request.search
      ?.trim()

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
          request.scheduledReviewId,
          'scheduledReviewId',
        ),
      )}/items/${encodeURIComponent(
        requiredId(
          request.scheduledReviewItemId,
          'scheduledReviewItemId',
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
    parsed.scheduledReviewId
      .toLowerCase() !==
    request.scheduledReviewId
      .toLowerCase()
  ) {
    throw new Error(
      'Scheduled Review remediation candidate response does not match the requested review.',
    )
  }

  if (
    parsed.scheduledReviewItemId
      .toLowerCase() !==
    request.scheduledReviewItemId
      .toLowerCase()
  ) {
    throw new Error(
      'Scheduled Review remediation candidate response does not match the requested review item.',
    )
  }

  if (
    parsed.scopeKey !==
    request.scopeKey
  ) {
    throw new Error(
      'Scheduled Review remediation candidate response does not match the requested certification scope.',
    )
  }

  return parsed
}

export async function getComplianceOperationsScheduledReviews(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  state:
    ComplianceScheduledReviewQueryState,
  signal?: AbortSignal,
): Promise<ComplianceOperationsScheduledReviewsListResponse> {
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
    buildComplianceScheduledReviewApiQuery(
      state,
    )

  const response =
    await apiClient.get<unknown>(
      `/api/compliance-operations/targets/${encodeURIComponent(
        issued.target.kind,
      )}/${encodeURIComponent(
        issued.target.id,
      )}/scheduled-reviews?${query.toString()}`,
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

export async function getComplianceOperationsScheduledReviewDetail(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  scheduledReviewId: string,
  signal?: AbortSignal,
): Promise<ComplianceOperationsScheduledReviewDetailResponse> {
  if (
    !validId(
      scheduledReviewId,
    )
  ) {
    throw new Error(
      'A valid Scheduled Review identifier is required.',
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
      )}/scheduled-reviews/${encodeURIComponent(
        scheduledReviewId,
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

  return parseDetailResponse(
    response.data,
    access,
    issued,
  )
}

export async function dispositionComplianceScheduledReviewItem(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  request: Readonly<{
    scheduledReviewId: string
    scheduledReviewItemId: string
    scopeKey: string
    expectedReviewConcurrencyToken: string
    expectedItemConcurrencyToken: string
    disposition: 'Approved' | 'Exception'
    reason?: string | null
    linkedWorkKind?:
      ComplianceOperationsScheduledReviewRemediationCandidateKind
      | null
    linkedWorkId?: string | null
  }>,
  signal?: AbortSignal,
) {
  const {
    issued,
    issuedKey,
  } =
    await authorizeOrganizationMutation(
      readScope,
      P.scheduledReviewsExecute,
      request.scopeKey,
      signal,
    )

  const remediation =
    normalizeRemediationPair(
      request.disposition,
      request.linkedWorkKind,
      request.linkedWorkId,
    )

  const response =
    await apiClient.post<unknown>(
      `${organizationMutationBase(
        issued.target.id,
      )}/${encodeURIComponent(
        requiredId(
          request.scheduledReviewId,
          'scheduledReviewId',
        ),
      )}/items/${encodeURIComponent(
        requiredId(
          request.scheduledReviewItemId,
          'scheduledReviewItemId',
        ),
      )}/disposition`,
      {
        expectedReviewConcurrencyToken:
          requiredId(
            request.expectedReviewConcurrencyToken,
            'expectedReviewConcurrencyToken',
          ),

        expectedItemConcurrencyToken:
          requiredId(
            request.expectedItemConcurrencyToken,
            'expectedItemConcurrencyToken',
          ),

        disposition:
          request.disposition,

        reason:
          normalizeReason(
            request.reason,
            request.disposition ===
              'Exception',
          ),

        linkedWorkKind:
          remediation.kind,

        linkedWorkId:
          remediation.id,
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

  return parseDispositionResult(
    response.data,
  )
}

export async function bulkApproveComplianceScheduledReviewItems(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  request: Readonly<{
    scheduledReviewId: string
    scopeKey: string
    expectedReviewConcurrencyToken: string
    items: readonly Readonly<{
      scheduledReviewItemId: string
      expectedItemConcurrencyToken: string
      reason?: string | null
    }>[]
  }>,
  signal?: AbortSignal,
) {
  if (
    request.items.length <
      1 ||
    request.items.length >
      100
  ) {
    throw new Error(
      'Bulk approval requires between 1 and 100 Scheduled Review items.',
    )
  }

  const itemIds =
    new Set<string>()

  for (
    const item
    of request.items
  ) {
    const itemId =
      requiredId(
        item.scheduledReviewItemId,
        'scheduledReviewItemId',
      )

    if (
      itemIds.has(
        itemId,
      )
    ) {
      throw new Error(
        'Bulk approval cannot contain duplicate Scheduled Review items.',
      )
    }

    itemIds.add(
      itemId,
    )
  }

  const {
    issued,
    issuedKey,
  } =
    await authorizeOrganizationMutation(
      readScope,
      P.scheduledReviewsBulkApprove,
      request.scopeKey,
      signal,
    )

  const response =
    await apiClient.post<unknown>(
      `${organizationMutationBase(
        issued.target.id,
      )}/${encodeURIComponent(
        requiredId(
          request.scheduledReviewId,
          'scheduledReviewId',
        ),
      )}/items/bulk-approve`,
      {
        expectedReviewConcurrencyToken:
          requiredId(
            request.expectedReviewConcurrencyToken,
            'expectedReviewConcurrencyToken',
          ),

        items:
          request.items.map(
            item => ({
              scheduledReviewItemId:
                requiredId(
                  item.scheduledReviewItemId,
                  'scheduledReviewItemId',
                ),

              expectedItemConcurrencyToken:
                requiredId(
                  item.expectedItemConcurrencyToken,
                  'expectedItemConcurrencyToken',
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

export async function attestComplianceScheduledReview(
  readScope:
    () =>
      ComplianceRequestScope
      | null,
  request: Readonly<{
    scheduledReviewId: string
    scopeKey: string
    expectedReviewConcurrencyToken: string
    statement: string
  }>,
  signal?: AbortSignal,
) {
  const statement =
    request.statement.trim()

  if (
    statement.length ===
      0
  ) {
    throw new Error(
      'An explicit attestation statement is required.',
    )
  }

  if (
    statement.length >
    4000
  ) {
    throw new Error(
      'Attestation statement cannot exceed 4000 characters.',
    )
  }

  const {
    issued,
    issuedKey,
  } =
    await authorizeOrganizationMutation(
      readScope,
      P.scheduledReviewsAttest,
      request.scopeKey,
      signal,
    )

  const response =
    await apiClient.post<unknown>(
      `${organizationMutationBase(
        issued.target.id,
      )}/${encodeURIComponent(
        requiredId(
          request.scheduledReviewId,
          'scheduledReviewId',
        ),
      )}/attest`,
      {
        expectedReviewConcurrencyToken:
          requiredId(
            request.expectedReviewConcurrencyToken,
            'expectedReviewConcurrencyToken',
          ),

        statement,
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

  return parseAttestationResult(
    response.data,
  )
}

export function complianceScheduledReviewErrorMessage(
  caught: unknown,
) {
  return caught instanceof
    Error
    ? caught.message
    : 'Scheduled Review operation failed.'
}