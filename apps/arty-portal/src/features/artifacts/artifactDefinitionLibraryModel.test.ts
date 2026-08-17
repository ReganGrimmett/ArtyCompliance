import {
  describe,
  expect,
  it,
} from 'vitest'

import type {
  ArtifactDefinitionRegistryState,
} from '../../services/api/artifactDefinitions'

import {
  artifactDefinitionDisplayName,
  filterArtifactDefinitions,
} from './artifactDefinitionLibraryModel'

function definition(
  values:
    Partial<ArtifactDefinitionRegistryState> &
    Pick<
      ArtifactDefinitionRegistryState,
      'id' | 'key'
    >,
): ArtifactDefinitionRegistryState {
  return {
    id: values.id,
    key: values.key,
    sourceType:
      values.sourceType ??
      'Organization',
    sourceOrganizationId:
      values.sourceOrganizationId ??
      null,
    status:
      values.status ??
      'Active',
    currentPublishedVersionNumber:
      values.currentPublishedVersionNumber ??
      null,
    draftBaseVersionNumber:
      values.draftBaseVersionNumber ??
      null,
    concurrencyToken:
      values.concurrencyToken ??
      'token',
  }
}

describe(
  'artifactDefinitionLibraryModel',
  () => {
    it(
      'creates a readable label from the stable internal key',
      () => {
        expect(
          artifactDefinitionDisplayName(
            'entra.conditional_access-policy',
          ),
        ).toBe(
          'Entra Conditional Access Policy',
        )
      },
    )

    it(
      'filters by readable name or stable key',
      () => {
        const items = [
          definition({
            id: '1',
            key:
              'entra.conditional_access_policy',
          }),
          definition({
            id: '2',
            key:
              'windows.bitlocker_configuration',
          }),
        ]

        expect(
          filterArtifactDefinitions(
            items,
            {
              query:
                'conditional access',
              status: '',
              sourceType: '',
            },
          ).map(
            item => item.id,
          ),
        ).toEqual(['1'])
      },
    )

    it(
      'filters by lifecycle status and source',
      () => {
        const items = [
          definition({
            id: '1',
            key: 'first',
            sourceType:
              'Organization',
            status: 'Active',
          }),
          definition({
            id: '2',
            key: 'second',
            sourceType:
              'Provider',
            status: 'Active',
          }),
          definition({
            id: '3',
            key: 'third',
            sourceType:
              'Provider',
            status: 'Retired',
          }),
        ]

        expect(
          filterArtifactDefinitions(
            items,
            {
              query: '',
              status: 'Active',
              sourceType: 'Provider',
            },
          ).map(
            item => item.id,
          ),
        ).toEqual(['2'])
      },
    )

    it(
      'sorts the visible library by display name',
      () => {
        const items = [
          definition({
            id: '2',
            key: 'zulu_definition',
          }),
          definition({
            id: '1',
            key: 'alpha_definition',
          }),
        ]

        expect(
          filterArtifactDefinitions(
            items,
            {
              query: '',
              status: '',
              sourceType: '',
            },
          ).map(
            item => item.id,
          ),
        ).toEqual([
          '1',
          '2',
        ])
      },
    )
  },
)
