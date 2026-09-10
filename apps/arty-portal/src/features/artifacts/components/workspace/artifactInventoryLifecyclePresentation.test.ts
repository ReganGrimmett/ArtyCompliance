import {
  describe,
  expect,
  it,
} from 'vitest'

import cardSource from './ArtifactInventoryCard.tsx?raw'
import chipSource from './ArtifactInventoryLifecycleChip.tsx?raw'
import tableSource from './ArtifactInventoryTable.tsx?raw'

import {
  resolveArtifactLifecyclePresentation,
} from './ArtifactInventoryLifecyclePresentation'

describe(
  'Artifact Inventory lifecycle presentation',
  () => {
    it(
      'gives Deleted precedence over Archived and canonical status',
      () => {
        const result =
          resolveArtifactLifecyclePresentation(
            'Active',
            true,
            true,
          )

        expect(result.label)
          .toBe('Deleted')

        expect(result.color)
          .toBe('error')

        expect(result.isDeleted)
          .toBe(true)
      },
    )

    it(
      'gives Archived precedence over canonical status',
      () => {
        const result =
          resolveArtifactLifecyclePresentation(
            'Active',
            true,
            false,
          )

        expect(result.label)
          .toBe('Archived')

        expect(result.isArchived)
          .toBe(true)
      },
    )

    it(
      'visually distinguishes active and finalized lifecycle states',
      () => {
        for (
          const status
          of [
            'Active',
            'Finalized',
          ]
        ) {
          const result =
            resolveArtifactLifecyclePresentation(
              status,
            )

          expect(result.color)
            .toBe('success')

          expect(result.label)
            .toBe(status)
        }
      },
    )

    it(
      'visually distinguishes draft and pending states without changing canonical labels',
      () => {
        for (
          const status
          of [
            'Draft',
            'Pending',
          ]
        ) {
          const result =
            resolveArtifactLifecyclePresentation(
              status,
            )

          expect(result.color)
            .toBe('warning')

          expect(result.label)
            .toBe(status)
        }
      },
    )

    it(
      'preserves unknown canonical lifecycle labels',
      () => {
        const result =
          resolveArtifactLifecyclePresentation(
            'Custom Governance State',
          )

        expect(result.label)
          .toBe(
            'Custom Governance State',
          )

        expect(result.color)
          .toBe('default')
      },
    )

    it(
      'uses the shared lifecycle indicator in card and table presentations',
      () => {
        expect(cardSource)
          .toContain(
            'ArtifactInventoryLifecycleChip',
          )

        expect(tableSource)
          .toContain(
            'ArtifactInventoryLifecycleChip',
          )
      },
    )

    it(
      'keeps canonical status sorting and Artifact actions intact',
      () => {
        expect(tableSource)
          .toContain(
            'field="status"',
          )

        expect(tableSource)
          .toContain(
            'ArtifactInventoryActions',
          )

        for (
          const marker
          of [
            'props.onArchive',
            'props.onRestore',
            'props.onDelete',
            'props.onRestoreDeleted',
          ]
        ) {
          expect(tableSource)
            .toContain(marker)
        }
      },
    )

    it(
      'provides accessible lifecycle context',
      () => {
        for (
          const marker
          of [
            'aria-label',
            'Lifecycle status:',
            'data-lifecycle-state',
            'presentation.description',
          ]
        ) {
          expect(chipSource)
            .toContain(marker)
        }
      },
    )
  },
)
