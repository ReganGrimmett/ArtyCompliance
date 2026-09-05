import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  buildOrganizationArtifactApplicabilitySelectionInputs,
  countUnavailableArtifactApplicabilitySelections,
  createOrganizationArtifactApplicabilityDraft,
  setOrganizationArtifactApplicabilitySelection,
} from './organizationArtifactApplicabilityEditorModel'

import type {
  ArtifactApplicabilityDefinition,
} from '../../../services/api/artifactApplicabilityConfiguration'

describe(
  'Organization Artifact applicability editor model',
  () => {
    it(
      'hydrates editable selections from the canonical Artifact projection',
      () => {
        expect(
          createOrganizationArtifactApplicabilityDraft([
            {
              definitionId:
                'definition-1',
              stableKey:
                'environment',
              name:
                'Environment',
              selectionMode:
                'Single',
              values: [
                {
                  valueId:
                    'value-1',
                  stableKey:
                    'production',
                  name:
                    'Production',
                },
              ],
            },
          ]),
        ).toEqual({
          'definition-1': [
            'value-1',
          ],
        })
      },
    )

    it(
      'normalizes and removes applicability selections',
      () => {
        const selected =
          setOrganizationArtifactApplicabilitySelection(
            {},
            'definition-1',
            [
              'value-2',
              'value-1',
              'value-1',
            ],
          )

        expect(
          selected,
        ).toEqual({
          'definition-1': [
            'value-1',
            'value-2',
          ],
        })

        expect(
          setOrganizationArtifactApplicabilitySelection(
            selected,
            'definition-1',
            [],
          ),
        ).toEqual({})
      },
    )

    it(
      'builds deterministic canonical replacement inputs',
      () => {
        expect(
          buildOrganizationArtifactApplicabilitySelectionInputs({
            'definition-b': [
              'value-2',
            ],
            'definition-a': [
              'value-3',
              'value-1',
            ],
          }),
        ).toEqual([
          {
            definitionId:
              'definition-a',
            valueIds: [
              'value-1',
              'value-3',
            ],
          },
          {
            definitionId:
              'definition-b',
            valueIds: [
              'value-2',
            ],
          },
        ])
      },
    )

    it(
      'detects archived or inactive historical selections before mutation',
      () => {
        const definitions:
          ArtifactApplicabilityDefinition[] = [
            {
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
                'token',
              values: [
                {
                  id:
                    'value-active',
                  targetOrganizationId:
                    'org-1',
                  definitionId:
                    'definition-1',
                  stableKey:
                    'production',
                  name:
                    'Production',
                  description:
                    null,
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
                    'value-token',
                },
              ],
            },
          ]

        expect(
          countUnavailableArtifactApplicabilitySelections(
            [
              {
                definitionId:
                  'definition-1',
                stableKey:
                  'environment',
                name:
                  'Environment',
                selectionMode:
                  'Single',
                values: [
                  {
                    valueId:
                      'value-archived',
                    stableKey:
                      'legacy',
                    name:
                      'Legacy',
                  },
                ],
              },
            ],
            definitions,
          ),
        ).toBe(1)
      },
    )
  },
)
