import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  filterArtifactTypes,
  findArtifactTypeByStableKey,
} from './artifactTypeSettingsModel'

import type {
  ArtifactTypeDefinition,
} from './artifactTypeSettingsModel'

function artifactType(
  overrides:
    Partial<ArtifactTypeDefinition>,
): ArtifactTypeDefinition {
  return {
    id:
      'type-1',
    targetOrganizationId:
      'org-1',
    ownerOrganizationId:
      'org-1',
    scope:
      'Organization',
    stableKey:
      'configuration-export',
    name:
      'Configuration Export',
    description:
      null,
    isActive:
      true,
    createdByUserId:
      'user-1',
    createdAtUtc:
      '2026-09-05T00:00:00Z',
    updatedByUserId:
      null,
    updatedAtUtc:
      null,
    concurrencyToken:
      'token-1',
    ...overrides,
  }
}

describe(
  'Artifact Type settings model',
  () => {
    it(
      'hides inactive types from normal selection',
      () => {
        const values = [
          artifactType({}),
          artifactType({
            id:
              'type-2',
            stableKey:
              'old-type',
            name:
              'Old Type',
            isActive:
              false,
          }),
        ]

        expect(
          filterArtifactTypes(
            values,
          ),
        ).toHaveLength(
          1,
        )
      },
    )

    it(
      'retains stable-key lookup independently of display name',
      () => {
        const value =
          artifactType({
            name:
              'Renamed Display Label',
          })

        expect(
          findArtifactTypeByStableKey(
            [value],
            'configuration-export',
          )?.name,
        ).toBe(
          'Renamed Display Label',
        )
      },
    )
  },
)
