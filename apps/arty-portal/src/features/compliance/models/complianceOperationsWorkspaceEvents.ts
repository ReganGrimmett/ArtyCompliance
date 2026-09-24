export const complianceWorkspaceRefreshEvent =
  'arty:compliance-operations:refresh'

const complianceWorkspaceRefreshChannel =
  'arty:compliance-operations:refresh:v1'

export type ComplianceWorkspaceRefreshDetail = {
  eventId: string
  targetKind: string
  targetId: string
  occurredAtUtc: string
  reason?: string
  sourceKey?: string
}

export type ComplianceWorkspaceRefreshMetadata = {
  reason?: string
  sourceKey?: string
}

let fallbackEventSequence =
  0

function normalize(
  value: string,
) {
  return value.trim()
}

function refreshEventId() {
  if (
    typeof crypto !==
      'undefined' &&
    typeof crypto.randomUUID ===
      'function'
  ) {
    return crypto.randomUUID()
  }

  fallbackEventSequence +=
    1

  return [
    Date.now().toString(
      36,
    ),
    fallbackEventSequence.toString(
      36,
    ),
  ].join(
    '-',
  )
}

function isRefreshDetail(
  value: unknown,
): value is ComplianceWorkspaceRefreshDetail {
  if (
    !value ||
    typeof value !==
      'object'
  ) {
    return false
  }

  const candidate =
    value as Partial<
      ComplianceWorkspaceRefreshDetail
    >

  return (
    typeof candidate.targetKind ===
      'string' &&
    typeof candidate.targetId ===
      'string'
  )
}

function matchesDetail(
  detail:
    Pick<
      ComplianceWorkspaceRefreshDetail,
      | 'targetKind'
      | 'targetId'
    >,
  targetKind: string,
  targetId: string,
) {
  return (
    normalize(
      detail.targetKind,
    ) ===
      normalize(
        targetKind,
      ) &&
    normalize(
      detail.targetId,
    ) ===
      normalize(
        targetId,
      )
  )
}

export function requestComplianceWorkspaceRefresh(
  targetKind: string,
  targetId: string,
  metadata:
    ComplianceWorkspaceRefreshMetadata =
      {},
): void {
  if (
    typeof window ===
      'undefined'
  ) {
    return
  }

  const normalizedKind =
    normalize(
      targetKind,
    )

  const normalizedId =
    normalize(
      targetId,
    )

  if (
    !normalizedKind ||
    !normalizedId
  ) {
    return
  }

  const detail:
    ComplianceWorkspaceRefreshDetail =
    {
      eventId:
        refreshEventId(),

      targetKind:
        normalizedKind,

      targetId:
        normalizedId,

      occurredAtUtc:
        new Date()
          .toISOString(),

      reason:
        metadata.reason
          ?.trim() ||
        undefined,

      sourceKey:
        metadata.sourceKey
          ?.trim() ||
        undefined,
    }

  /*
   * Same-document delivery updates every currently mounted Compliance
   * Operations projection for the target immediately.
   */
  window.dispatchEvent(
    new CustomEvent<
      ComplianceWorkspaceRefreshDetail
    >(
      complianceWorkspaceRefreshEvent,
      {
        detail,
      },
    ),
  )

  /*
   * BroadcastChannel extends the same target-scoped invalidation to
   * other open Arty tabs/windows without server polling or a hard
   * browser refresh. The subscriber deduplicates the local and
   * broadcast copies by eventId.
   */
  if (
    typeof BroadcastChannel !==
      'undefined'
  ) {
    const channel =
      new BroadcastChannel(
        complianceWorkspaceRefreshChannel,
      )

    channel.postMessage(
      detail,
    )

    channel.close()
  }
}

export function matchesComplianceRefreshEvent(
  event: Event,
  targetKind: string,
  targetId: string,
): boolean {
  const detail =
    (
      event as CustomEvent<
        Partial<
          ComplianceWorkspaceRefreshDetail
        >
      >
    ).detail

  if (
    !detail ||
    typeof detail.targetKind !==
      'string' ||
    typeof detail.targetId !==
      'string'
  ) {
    return false
  }

  return matchesDetail(
    {
      targetKind:
        detail.targetKind,

      targetId:
        detail.targetId,
    },
    targetKind,
    targetId,
  )
}

export function subscribeComplianceWorkspaceRefresh(
  targetKind: string,
  targetId: string,
  listener:
    (
      detail:
        ComplianceWorkspaceRefreshDetail,
    ) => void,
) {
  if (
    typeof window ===
      'undefined'
  ) {
    return () => {}
  }

  const seen =
    new Set<string>()

  const accept =
    (
      detail:
        ComplianceWorkspaceRefreshDetail,
    ) => {
      if (
        !matchesDetail(
          detail,
          targetKind,
          targetId,
        )
      ) {
        return
      }

      const eventId =
        detail.eventId?.trim()

      if (
        eventId &&
        seen.has(
          eventId,
        )
      ) {
        return
      }

      if (eventId) {
        seen.add(
          eventId,
        )

        if (
          seen.size >
          128
        ) {
          seen.clear()
          seen.add(
            eventId,
          )
        }
      }

      listener(
        detail,
      )
    }

  const localHandler =
    (
      event:
        Event,
    ) => {
      const detail =
        (
          event as CustomEvent<
            unknown
          >
        ).detail

      if (
        isRefreshDetail(
          detail,
        )
      ) {
        accept(
          detail,
        )
      }
    }

  window.addEventListener(
    complianceWorkspaceRefreshEvent,
    localHandler,
  )

  let channel:
    BroadcastChannel |
    null =
      null

  let channelHandler:
    (
      event:
        MessageEvent<
          unknown
        >,
    ) => void =
      () => {}

  if (
    typeof BroadcastChannel !==
      'undefined'
  ) {
    channel =
      new BroadcastChannel(
        complianceWorkspaceRefreshChannel,
      )

    channelHandler =
      event => {
        if (
          isRefreshDetail(
            event.data,
          )
        ) {
          accept(
            event.data,
          )
        }
      }

    channel.addEventListener(
      'message',
      channelHandler,
    )
  }

  return () => {
    window.removeEventListener(
      complianceWorkspaceRefreshEvent,
      localHandler,
    )

    if (channel) {
      channel.removeEventListener(
        'message',
        channelHandler,
      )

      channel.close()
    }
  }
}