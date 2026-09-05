import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  sortArtifactApplicabilityDefinitions,
} from './artifactApplicabilitySettingsModel'

import type {
  ArtifactApplicabilityDefinition,
} from '../../../services/api/artifactApplicabilityConfiguration'

function definition(
  overrides:
    Partial<ArtifactApplicabilityDefinition>,
): ArtifactApplicabilityDefinition {
  return {
    id:
      'definition-1',
    targetOrganizationId:
      'org-1',
    stableKey:
      'environment',
    name:
      'Environment',
    description:
      null,
    selectionMode:
      'Single',
    displayOrder:
      0,
    isActive:
      true,
    isArchived:
      false,
    createdAtUtc:
      '2026-09-05T00:00:00Z',
    updatedAtUtc:
      '2026-09-05T00:00:00Z',
    concurrencyToken:
      'token-1',
    values:
      [],
    ...overrides,
  }
}

describe(
  'Artifact applicability settings model',
  () => {
    it(
      'sorts definitions and values by configured display order',
      () => {
        const result =
          sortArtifactApplicabilityDefinitions([
            definition({
              id:
                'second',
              name:
                'Device Type',
              displayOrder:
                20,
            }),
            definition({
              id:
                'first',
              name:
                'Environment',
              displayOrder:
                10,
              values: [
                {
                  id:
                    'value-2',
                  targetOrganizationId:
                    'org-1',
                  definitionId:
                    'first',
                  stableKey:
                    'production',
                  name:
                    'Production',
                  description:
                    null,
                  displayOrder:
                    20,
                  isActive:
                    true,
                  isArchived:
                    false,
                  createdAtUtc:
                    '2026-09-05T00:00:00Z',
                  updatedAtUtc:
                    '2026-09-05T00:00:00Z',
                  concurrencyToken:
                    'value-token-2',
                },
                {
                  id:
                    'value-1',
                  targetOrganizationId:
                    'org-1',
                  definitionId:
                    'first',
                  stableKey:
                    'development',
                  name:
                    'Development',
                  description:
                    null,
                  displayOrder:
                    10,
                  isActive:
                    true,
                  isArchived:
                    false,
                  createdAtUtc:
                    '2026-09-05T00:00:00Z',
                  updatedAtUtc:
                    '2026-09-05T00:00:00Z',
                  concurrencyToken:
                    'value-token-1',
                },
              ],
            }),
          ])

        expect(
          result.map(
            value =>
              value.id,
          ),
        ).toEqual([
          'first',
          'second',
        ])

        expect(
          result[0].values.map(
            value =>
              value.id,
          ),
        ).toEqual([
          'value-1',
          'value-2',
        ])
      },
    )
  },
)