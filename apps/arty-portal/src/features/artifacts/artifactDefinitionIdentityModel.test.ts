import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  deriveArtifactDefinitionKey,
} from './artifactDefinitionIdentityModel'

describe(
  'artifactDefinitionIdentityModel',
  () => {
    it(
      'derives a lowercase stable key from a display name',
      () => {
        expect(
          deriveArtifactDefinitionKey(
            'Conditional Access Policy',
          ),
        ).toBe(
          'conditional_access_policy',
        )
      },
    )

    it(
      'normalizes punctuation and diacritics',
      () => {
        expect(
          deriveArtifactDefinitionKey(
            'ConfiguraÃ§Ã£o & SeguranÃ§a',
          ),
        ).toBe(
          'configuracao_and_seguranca',
        )
      },
    )

    it(
      'generates the next readable key when the base is already occupied',
      () => {
        expect(
          deriveArtifactDefinitionKey(
            'Conditional Access Policy',
            [
              'conditional_access_policy',
              'conditional_access_policy_2',
            ],
          ),
        ).toBe(
          'conditional_access_policy_3',
        )
      },
    )

    it(
      'never returns an empty key',
      () => {
        expect(
          deriveArtifactDefinitionKey(
            '***',
          ),
        ).toBe(
          'artifact_definition',
        )
      },
    )

    it(
      'limits generated key length',
      () => {
        const result =
          deriveArtifactDefinitionKey(
            'A'.repeat(300),
          )

        expect(
          result.length,
        ).toBeLessThanOrEqual(
          120,
        )
      },
    )
  },
)

