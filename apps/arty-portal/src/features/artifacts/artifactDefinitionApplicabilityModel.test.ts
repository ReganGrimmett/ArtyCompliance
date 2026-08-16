import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  createDefaultArtifactApplicability,
  effectiveArtifactApplicability,
  validateArtifactApplicability,
} from './artifactDefinitionApplicabilityModel'

describe(
  'Artifact Definition applicability model',
  () => {
    it(
      'creates explicit unrestricted defaults',
      () => {
        expect(
          createDefaultArtifactApplicability(),
        ).toEqual({
          technologyMode:
            'Unrestricted',
          technologyDefinitionIds:
            [],
          serviceAgreementMode:
            'Unrestricted',
          serviceAgreementDefinitionIds:
            [],
        })
      },
    )

    it(
      'uses unrestricted defaults for legacy null applicability',
      () => {
        expect(
          effectiveArtifactApplicability(
            null,
          ),
        ).toEqual(
          createDefaultArtifactApplicability(),
        )
      },
    )

    it(
      'rejects restricted technology applicability without associations',
      () => {
        expect(
          validateArtifactApplicability({
            technologyMode:
              'Restricted',
            technologyDefinitionIds:
              [],
            serviceAgreementMode:
              'Unrestricted',
            serviceAgreementDefinitionIds:
              [],
          }),
        ).toContain(
          'Restricted technology applicability requires at least one in-scope technology.',
        )
      },
    )

    it(
      'rejects restricted service-agreement applicability without associations',
      () => {
        expect(
          validateArtifactApplicability({
            technologyMode:
              'Unrestricted',
            technologyDefinitionIds:
              [],
            serviceAgreementMode:
              'Restricted',
            serviceAgreementDefinitionIds:
              [],
          }),
        ).toContain(
          'Restricted service-agreement applicability requires at least one service agreement.',
        )
      },
    )

    it(
      'accepts valid restricted technology and service-agreement associations',
      () => {
        expect(
          validateArtifactApplicability({
            technologyMode:
              'Restricted',
            technologyDefinitionIds: [
              'technology-1',
            ],
            serviceAgreementMode:
              'Restricted',
            serviceAgreementDefinitionIds: [
              'agreement-1',
            ],
          }),
        ).toEqual([])
      },
    )

    it(
      'requires restricted technology applicability when workspace governance requires technology associations',
      () => {
        expect(
          validateArtifactApplicability(
            {
              technologyMode:
                'Unrestricted',
              technologyDefinitionIds:
                [],
              serviceAgreementMode:
                'Unrestricted',
              serviceAgreementDefinitionIds:
                [],
            },
            {
              requireTechnologyAssociations:
                true,
            },
          ),
        ).toContain(
          'Workspace governance requires technology associations; technology applicability must be Restricted.',
        )
      },
    )

    it(
      'requires restricted service-agreement applicability when workspace governance requires service-agreement associations',
      () => {
        expect(
          validateArtifactApplicability(
            null,
            {
              requireServiceAgreementAssociations:
                true,
            },
          ),
        ).toContain(
          'Workspace governance requires service-agreement associations; service-agreement applicability must be Restricted.',
        )
      },
    )
  },
)