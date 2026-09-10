import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  clearGovernedRichTextDraftRecovery,
  governedRichTextDraftRecoveryKey,
  readGovernedRichTextDraftRecovery,
  writeGovernedRichTextDraftRecovery,
} from './GovernedRichTextDraftRecovery'

import type {
  GovernedRichTextDraftRecoveryIdentity,
} from './GovernedRichTextDraftRecovery'

class MemoryStorage
  implements Storage {
  private readonly values =
    new Map<
      string,
      string
    >()

  get length() {
    return this.values.size
  }

  clear() {
    this.values.clear()
  }

  getItem(
    key: string,
  ) {
    return this.values.get(
      key,
    ) ??
    null
  }

  key(
    index: number,
  ) {
    return [
      ...this.values.keys(),
    ][index] ??
    null
  }

  removeItem(
    key: string,
  ) {
    this.values.delete(
      key,
    )
  }

  setItem(
    key: string,
    value: string,
  ) {
    this.values.set(
      key,
      value,
    )
  }
}

const identity:
  GovernedRichTextDraftRecoveryIdentity = {
    organizationId:
      'organization-a',
    resourceType:
      'ArtifactNarrative',
    resourceId:
      'artifact-a',
    assessmentId:
      null,
  }

describe(
  'governed rich-text draft recovery',
  () => {
    it(
      'creates a stable resource-scoped recovery key',
      () => {
        expect(
          governedRichTextDraftRecoveryKey(
            identity,
          ),
        ).toBe(
          'arty.richText.recovery.v1:organization-a:ArtifactNarrative:artifact-a:-',
        )
      },
    )

    it(
      'restores a draft when its base still matches server state',
      () => {
        const storage =
          new MemoryStorage()

        expect(
          writeGovernedRichTextDraftRecovery(
            identity,
            'base-a',
            'draft-a',
            {
              content:
                'draft',
            },
            storage,
          ),
        ).toBe(
          'stored',
        )

        expect(
          readGovernedRichTextDraftRecovery<{
            content: string
          }>(
            identity,
            'base-a',
            storage,
          ),
        ).toMatchObject({
          kind:
            'recoverable',
          draft: {
            content:
              'draft',
          },
        })
      },
    )

    it(
      'reports conflict rather than silently applying recovery over newer server state',
      () => {
        const storage =
          new MemoryStorage()

        writeGovernedRichTextDraftRecovery(
          identity,
          'base-a',
          'draft-a',
          {
            content:
              'draft',
          },
          storage,
        )

        expect(
          readGovernedRichTextDraftRecovery(
            identity,
            'server-b',
            storage,
          ),
        ).toMatchObject({
          kind:
            'conflict',
          baseFingerprint:
            'base-a',
        })
      },
    )

    it(
      'clears recovery when the draft already equals persisted state',
      () => {
        const storage =
          new MemoryStorage()

        writeGovernedRichTextDraftRecovery(
          identity,
          'base-a',
          'draft-a',
          {
            content:
              'draft',
          },
          storage,
        )

        expect(
          readGovernedRichTextDraftRecovery(
            identity,
            'draft-a',
            storage,
          ),
        ).toBeNull()

        expect(
          storage.length,
        ).toBe(
          0,
        )
      },
    )

    it(
      'does not persist a clean draft',
      () => {
        const storage =
          new MemoryStorage()

        expect(
          writeGovernedRichTextDraftRecovery(
            identity,
            'same',
            'same',
            {
              content:
                'same',
            },
            storage,
          ),
        ).toBe(
          'cleared',
        )

        expect(
          storage.length,
        ).toBe(
          0,
        )
      },
    )

    it(
      'rejects lease credentials from recovery payloads',
      () => {
        const storage =
          new MemoryStorage()

        expect(
          writeGovernedRichTextDraftRecovery(
            identity,
            'base',
            'draft',
            {
              nested: {
                editLeaseToken:
                  'must-not-persist',
              },
            },
            storage,
          ),
        ).toBe(
          'forbidden',
        )

        expect(
          storage.length,
        ).toBe(
          0,
        )
      },
    )

    it(
      'rejects concurrency and signed storage material',
      () => {
        const storage =
          new MemoryStorage()

        expect(
          writeGovernedRichTextDraftRecovery(
            identity,
            'base',
            'draft',
            {
              concurrencyToken:
                'stale-token',
            },
            storage,
          ),
        ).toBe(
          'forbidden',
        )

        expect(
          writeGovernedRichTextDraftRecovery(
            identity,
            'base',
            'draft',
            {
              downloadUri:
                'https://signed.example',
            },
            storage,
          ),
        ).toBe(
          'forbidden',
        )
      },
    )

    it(
      'drops expired recovery data',
      () => {
        const storage =
          new MemoryStorage()

        writeGovernedRichTextDraftRecovery(
          identity,
          'base',
          'draft',
          {
            content:
              'draft',
          },
          storage,
        )

        const key =
          governedRichTextDraftRecoveryKey(
            identity,
          )

        const envelope =
          JSON.parse(
            storage.getItem(
              key,
            )!,
          )

        envelope.updatedAtUtc =
          '2000-01-01T00:00:00.000Z'

        storage.setItem(
          key,
          JSON.stringify(
            envelope,
          ),
        )

        expect(
          readGovernedRichTextDraftRecovery(
            identity,
            'base',
            storage,
          ),
        ).toBeNull()

        expect(
          storage.length,
        ).toBe(
          0,
        )
      },
    )

    it(
      'drops malformed recovery data',
      () => {
        const storage =
          new MemoryStorage()

        storage.setItem(
          governedRichTextDraftRecoveryKey(
            identity,
          ),
          '{not-json',
        )

        expect(
          readGovernedRichTextDraftRecovery(
            identity,
            'base',
            storage,
          ),
        ).toBeNull()

        expect(
          storage.length,
        ).toBe(
          0,
        )
      },
    )

    it(
      'supports explicit recovery cleanup after successful persistence',
      () => {
        const storage =
          new MemoryStorage()

        writeGovernedRichTextDraftRecovery(
          identity,
          'base',
          'draft',
          {
            content:
              'draft',
          },
          storage,
        )

        clearGovernedRichTextDraftRecovery(
          identity,
          storage,
        )

        expect(
          storage.length,
        ).toBe(
          0,
        )
      },
    )
  },
)
