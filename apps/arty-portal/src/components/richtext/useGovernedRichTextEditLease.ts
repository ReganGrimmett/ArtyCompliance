import {
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
} from 'react'

import {
  acquireGovernedRichTextEditLease,
  governedRichTextEditLeaseError,
  heartbeatGovernedRichTextEditLease,
  releaseGovernedRichTextEditLease,
} from '../../services/api/governedRichTextEditLeases'

import type {
  GovernedRichTextEditLease,
  GovernedRichTextEditLeaseReleaseReason,
  GovernedRichTextEditLeaseResourceType,
} from '../../services/api/governedRichTextEditLeases'

export type GovernedRichTextEditLeaseState =
  | 'idle'
  | 'acquiring'
  | 'owned'
  | 'held'
  | 'offline'
  | 'expired'
  | 'error'

export type GovernedRichTextEditLeaseController = {
  state:
    GovernedRichTextEditLeaseState
  lease:
    GovernedRichTextEditLease | null
  clientInstanceId: string
  canEdit: boolean
  viewOnly: boolean
  error: string | null
  acquire: () =>
    Promise<void>
  heartbeat: () =>
    Promise<void>
  release: (
    reason?:
      GovernedRichTextEditLeaseReleaseReason,
  ) =>
    Promise<void>
}

type Options = {
  organizationId: string
  resourceType:
    GovernedRichTextEditLeaseResourceType
  resourceId: string
  assessmentId?: string | null
  enabled?: boolean
}

const heartbeatIntervalMilliseconds =
  30_000

const releaseDelayMilliseconds =
  250

const clientInstanceStorageKey =
  'arty.richText.editLease.clientInstanceId'

const pendingReleaseTimers =
  new Map<
    string,
    number
  >()

function createClientInstanceId() {
  if (
    typeof window !==
      'undefined' &&
    window.crypto
      ?.randomUUID
  ) {
    return window.crypto
      .randomUUID()
  }

  return (
    `arty-${Date.now()}-` +
    Math.random()
      .toString(36)
      .slice(2)
  )
}

function getOrCreateClientInstanceId() {
  if (
    typeof window ===
      'undefined'
  ) {
    return createClientInstanceId()
  }

  try {
    const existing =
      window.sessionStorage
        .getItem(
          clientInstanceStorageKey,
        )

    if (existing) {
      return existing
    }

    const created =
      createClientInstanceId()

    window.sessionStorage
      .setItem(
        clientInstanceStorageKey,
        created,
      )

    return created
  } catch {
    return createClientInstanceId()
  }
}

function browserIsOnline() {
  if (
    typeof navigator ===
      'undefined'
  ) {
    return true
  }

  return navigator.onLine
}

function leaseIsLocallyValid(
  lease:
    GovernedRichTextEditLease | null,
) {
  if (
    !lease ||
    !lease.isActive ||
    !lease.isOwnedByCurrentClient ||
    !lease.leaseToken
  ) {
    return false
  }

  const expires =
    Date.parse(
      lease.expiresAtUtc,
    )

  return (
    !Number.isNaN(
      expires,
    ) &&
    expires >
      Date.now()
  )
}

function releaseKey(
  organizationId: string,
  resourceType:
    GovernedRichTextEditLeaseResourceType,
  resourceId: string,
  clientInstanceId: string,
) {
  return [
    organizationId,
    resourceType,
    resourceId,
    clientInstanceId,
  ].join(
    ':',
  )
}

function cancelPendingRelease(
  key: string,
) {
  if (
    typeof window ===
      'undefined'
  ) {
    return
  }

  const timer =
    pendingReleaseTimers
      .get(
        key,
      )

  if (
    timer ===
      undefined
  ) {
    return
  }

  window.clearTimeout(
    timer,
  )

  pendingReleaseTimers
    .delete(
      key,
    )
}

function schedulePendingRelease(
  key: string,
  release:
    () => Promise<void>,
) {
  if (
    typeof window ===
      'undefined'
  ) {
    return
  }

  cancelPendingRelease(
    key,
  )

  const timer =
    window.setTimeout(
      () => {
        pendingReleaseTimers
          .delete(
            key,
          )

        void release()
      },
      releaseDelayMilliseconds,
    )

  pendingReleaseTimers
    .set(
      key,
      timer,
    )
}

export default function useGovernedRichTextEditLease({
  organizationId,
  resourceType,
  resourceId,
  assessmentId = null,
  enabled = true,
}: Options):
  GovernedRichTextEditLeaseController {
  const [
    clientInstanceId,
  ] =
    useState<string>(
      getOrCreateClientInstanceId,
    )

  const [
    state,
    setState,
  ] =
    useState<
      GovernedRichTextEditLeaseState
    >(
      enabled
        ? 'acquiring'
        : 'idle',
    )

  const stateRef =
    useRef<
      GovernedRichTextEditLeaseState
    >(
      enabled
        ? 'acquiring'
        : 'idle',
    )

  const [
    lease,
    setLease,
  ] =
    useState<
      GovernedRichTextEditLease | null
    >(
      null,
    )

  const leaseRef =
    useRef<
      GovernedRichTextEditLease | null
    >(
      null,
    )

  const [
    error,
    setError,
  ] =
    useState<
      string | null
    >(
      null,
    )

  const mountedRef =
    useRef(
      false,
    )

  const requestAbortRef =
    useRef<
      AbortController | null
    >(
      null,
    )

  const key =
    useMemo(
      () =>
        releaseKey(
          organizationId,
          resourceType,
          resourceId,
          clientInstanceId,
        ),
      [
        clientInstanceId,
        organizationId,
        resourceId,
        resourceType,
      ],
    )

  const transition =
    useCallback(
      (
        next:
          GovernedRichTextEditLeaseState,
      ) => {
        stateRef.current =
          next

        setState(
          next,
        )
      },
      [],
    )

  const storeLease =
    useCallback(
      (
        next:
          GovernedRichTextEditLease | null,
      ) => {
        leaseRef.current =
          next

        setLease(
          next,
        )
      },
      [],
    )

  const acquire =
    useCallback(
      async () => {
        if (
          !enabled ||
          !resourceId
        ) {
          transition(
            'idle',
          )

          return
        }

        if (
          !browserIsOnline()
        ) {
          transition(
            'offline',
          )

          return
        }

        requestAbortRef.current
          ?.abort()

        const controller =
          new AbortController()

        requestAbortRef.current =
          controller

        transition(
          'acquiring',
        )

        setError(
          null,
        )

        try {
          const next =
            await acquireGovernedRichTextEditLease(
              organizationId,
              resourceType,
              resourceId,
              {
                clientInstanceId,
                assessmentId,
              },
              controller.signal,
            )

          if (
            controller.signal
              .aborted ||
            !mountedRef.current
          ) {
            return
          }

          storeLease(
            next,
          )

          transition(
            next.isOwnedByCurrentClient &&
            next.leaseToken
              ? 'owned'
              : 'held',
          )
        } catch (
          caught
        ) {
          if (
            controller.signal
              .aborted ||
            !mountedRef.current
          ) {
            return
          }

          const parsed =
            governedRichTextEditLeaseError(
              caught,
            )

          if (
            parsed.code ===
              'rich_text.edit_lease.held'
          ) {
            storeLease(
              parsed.lease,
            )

            setError(
              parsed.message,
            )

            transition(
              'held',
            )

            return
          }

          if (
            parsed.status ===
              null
          ) {
            setError(
              parsed.message,
            )

            transition(
              'offline',
            )

            return
          }

          setError(
            parsed.message,
          )

          transition(
            'error',
          )
        }
      },
      [
        assessmentId,
        clientInstanceId,
        enabled,
        organizationId,
        resourceId,
        resourceType,
        storeLease,
        transition,
      ],
    )

  const heartbeat =
    useCallback(
      async () => {
        const current =
          leaseRef.current

        if (
          !enabled ||
          !current ||
          !current.leaseToken ||
          !current.isOwnedByCurrentClient
        ) {
          return
        }

        if (
          !browserIsOnline()
        ) {
          transition(
            'offline',
          )

          return
        }

        try {
          const next =
            await heartbeatGovernedRichTextEditLease(
              organizationId,
              resourceType,
              resourceId,
              {
                leaseToken:
                  current.leaseToken,

                clientInstanceId,

                assessmentId,
              },
            )

          if (
            !mountedRef.current
          ) {
            return
          }

          storeLease(
            next,
          )

          setError(
            null,
          )

          transition(
            'owned',
          )
        } catch (
          caught
        ) {
          if (
            !mountedRef.current
          ) {
            return
          }

          const parsed =
            governedRichTextEditLeaseError(
              caught,
            )

          if (
            parsed.code ===
              'rich_text.edit_lease.expired' ||
            parsed.code ===
              'rich_text.edit_lease.released'
          ) {
            if (
              parsed.lease
            ) {
              storeLease(
                parsed.lease,
              )
            }

            setError(
              parsed.message,
            )

            transition(
              'expired',
            )

            return
          }

          if (
            parsed.status ===
              null
          ) {
            setError(
              parsed.message,
            )

            transition(
              'offline',
            )

            return
          }

          setError(
            parsed.message,
          )

          transition(
            parsed.status ===
              409
              ? 'expired'
              : 'error',
          )
        }
      },
      [
        assessmentId,
        clientInstanceId,
        enabled,
        organizationId,
        resourceId,
        resourceType,
        storeLease,
        transition,
      ],
    )

  const release =
    useCallback(
      async (
        reason:
          GovernedRichTextEditLeaseReleaseReason =
            'ClientRelease',
      ) => {
        const current =
          leaseRef.current

        if (
          !current
            ?.leaseToken ||
          !current
            .isOwnedByCurrentClient
        ) {
          return
        }

        try {
          const released =
            await releaseGovernedRichTextEditLease(
              organizationId,
              resourceType,
              resourceId,
              {
                leaseToken:
                  current.leaseToken,

                clientInstanceId,

                assessmentId,

                reason,
              },
            )

          if (
            mountedRef.current
          ) {
            storeLease(
              released,
            )

            setError(
              null,
            )

            transition(
              'idle',
            )
          }
        } catch (
          caught
        ) {
          if (
            !mountedRef.current
          ) {
            return
          }

          const parsed =
            governedRichTextEditLeaseError(
              caught,
            )

          setError(
            parsed.message,
          )

          if (
            parsed.status ===
              null
          ) {
            transition(
              'offline',
            )
          }
          else {
            transition(
              'error',
            )
          }
        }
      },
      [
        assessmentId,
        clientInstanceId,
        organizationId,
        resourceId,
        resourceType,
        storeLease,
        transition,
      ],
    )

  useEffect(
    () => {
      mountedRef.current =
        true

      cancelPendingRelease(
        key,
      )

      const acquireTimer =
        window.setTimeout(
          () => {
            void acquire()
          },
          0,
        )

      const handleOffline =
        () => {
          if (
            leaseRef.current
              ?.isOwnedByCurrentClient
          ) {
            transition(
              'offline',
            )
          }
        }

      const handleOnline =
        () => {
          const current =
            leaseRef.current

          if (
            current &&
            leaseIsLocallyValid(
              current,
            )
          ) {
            void heartbeat()

            return
          }

          void acquire()
        }

      const handleVisibilityChange =
        () => {
          if (
            document.visibilityState !==
              'visible'
          ) {
            return
          }

          const current =
            leaseRef.current

          if (
            current &&
            leaseIsLocallyValid(
              current,
            )
          ) {
            void heartbeat()

            return
          }

          void acquire()
        }

      const releaseSnapshot =
        async () => {
          const current =
            leaseRef.current

          if (
            !current
              ?.leaseToken ||
            !current
              .isOwnedByCurrentClient
          ) {
            return
          }

          try {
            await releaseGovernedRichTextEditLease(
              organizationId,
              resourceType,
              resourceId,
              {
                leaseToken:
                  current.leaseToken,

                clientInstanceId,

                assessmentId,

                reason:
                  'Navigation',
              },
            )
          } catch {
            /*
             * Release is best effort during teardown.
             * Server-side lease expiration remains the
             * authoritative fallback.
             */
          }
        }

      const handlePageHide =
        () => {
          void releaseSnapshot()
        }

      window.addEventListener(
        'offline',
        handleOffline,
      )

      window.addEventListener(
        'online',
        handleOnline,
      )

      window.addEventListener(
        'pagehide',
        handlePageHide,
      )

      document.addEventListener(
        'visibilitychange',
        handleVisibilityChange,
      )

      return () => {
        mountedRef.current =
          false

        window.clearTimeout(
          acquireTimer,
        )

        requestAbortRef.current
          ?.abort()

        window.removeEventListener(
          'offline',
          handleOffline,
        )

        window.removeEventListener(
          'online',
          handleOnline,
        )

        window.removeEventListener(
          'pagehide',
          handlePageHide,
        )

        document.removeEventListener(
          'visibilitychange',
          handleVisibilityChange,
        )

        /*
         * Delay release briefly so React development
         * StrictMode mount/unmount replay can cancel the
         * release when the same editing controller remounts.
         */
        schedulePendingRelease(
          key,
          releaseSnapshot,
        )
      }
    },
    [
      acquire,
      assessmentId,
      clientInstanceId,
      heartbeat,
      key,
      organizationId,
      resourceId,
      resourceType,
      transition,
    ],
  )

  useEffect(
    () => {
      if (
        !enabled ||
        state !==
          'owned' ||
        !lease
          ?.leaseToken
      ) {
        return
      }

      const timer =
        window.setInterval(
          () => {
            void heartbeat()
          },
          heartbeatIntervalMilliseconds,
        )

      return () => {
        window.clearInterval(
          timer,
        )
      }
    },
    [
      enabled,
      heartbeat,
      lease?.leaseToken,
      state,
    ],
  )

  useEffect(
    () => {
      if (
        !lease ||
        !lease.isOwnedByCurrentClient ||
        !lease.leaseToken
      ) {
        return
      }

      const expires =
        Date.parse(
          lease.expiresAtUtc,
        )

      if (
        Number.isNaN(
          expires,
        )
      ) {
        return
      }

      const delay =
        Math.max(
          0,
          expires -
            Date.now() +
            50,
        )

      const timer =
        window.setTimeout(
          () => {
            const current =
              leaseRef.current

            if (
              !current ||
              !current
                .isOwnedByCurrentClient ||
              current.leaseToken !==
                lease.leaseToken
            ) {
              return
            }

            if (
              !leaseIsLocallyValid(
                current,
              )
            ) {
              transition(
                'expired',
              )
            }
          },
          delay,
        )

      return () => {
        window.clearTimeout(
          timer,
        )
      }
    },
    [
      lease,
      transition,
    ],
  )

  const locallyValid =
    leaseIsLocallyValid(
      lease,
    )

  const canEdit =
    enabled &&
    locallyValid &&
    (
      state ===
        'owned' ||
      state ===
        'offline'
    )

  return {
    state,
    lease,
    clientInstanceId,
    canEdit,
    viewOnly:
      enabled &&
      !canEdit,
    error,
    acquire,
    heartbeat,
    release,
  }
}
