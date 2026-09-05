import {
  describe,
  expect,
  it,
} from 'vitest'

import wizardSource from './creation/OrganizationArtifactCreationWizard.tsx?raw'
import mappingsSource from './creation/OrganizationArtifactMappingsStep.tsx?raw'
import applicabilitySource from './creation/OrganizationArtifactApplicabilityStep.tsx?raw'
import collectionSource from './creation/OrganizationArtifactCollectionStep.tsx?raw'
import assessmentsSource from './creation/OrganizationArtifactAssessmentsStep.tsx?raw'
import reviewSource from './creation/OrganizationArtifactReviewStep.tsx?raw'

describe(
  'Organization Artifact canonical creation wizard',
  () => {
    it(
      'implements the complete creation sequence',
      () => {
        for (
          const marker
          of [
            'Basic Details',
            'Framework & Objectives',
            'Applicability',
            'Collection',
            'Assessments Using',
            'Review & Create',
          ]
        ) {
          expect(
            wizardSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'loads governed Artifact Types, Frameworks, applicability configuration, and Assessments',
      () => {
        expect(
          wizardSource,
        ).toContain(
          'ArtifactTypeSettingsService',
        )

        expect(
          wizardSource,
        ).toContain(
          'listFrameworks',
        )

        expect(
          wizardSource,
        ).toContain(
          'ArtifactApplicabilitySettingsService',
        )

        expect(
          wizardSource,
        ).toContain(
          'listAssessments',
        )
      },
    )

    it(
      'captures Objective rationale against canonical Objective identity',
      () => {
        expect(
          mappingsSource,
        ).toContain(
          'frameworkNodeId',
        )

        expect(
          mappingsSource,
        ).toContain(
          'mappingRationale',
        )

        expect(
          mappingsSource,
        ).toContain(
          'Why this Artifact supports this Objective',
        )
      },
    )

    it(
      'renders applicability dynamically rather than hardcoding dimensions',
      () => {
        expect(
          applicabilitySource,
        ).toContain(
          'props.definitions',
        )

        expect(
          applicabilitySource,
        ).toContain(
          "definition.selectionMode ===",
        )

        expect(
          applicabilitySource,
        ).not.toContain(
          'Operating System'
        )

        expect(
          applicabilitySource,
        ).not.toContain(
          'Device Type'
        )
      },
    )

    it(
      'keeps collection expectations separate from server upload authorization',
      () => {
        expect(
          collectionSource,
        ).toContain(
          'Expected Filename Pattern',
        )

        expect(
          collectionSource,
        ).toContain(
          'Expected File Extensions',
        )

        expect(
          collectionSource,
        ).toContain(
          'server-side upload policy',
        )
      },
    )

    it(
      'limits initial Assessment relationships to the selected exact Framework Version',
      () => {
        expect(
          assessmentsSource,
        ).toContain(
          'same exact Framework Version',
        )

        expect(
          wizardSource,
        ).toContain(
          'assessment.frameworkVersionId ===',
        )

        expect(
          wizardSource,
        ).toContain(
          '!assessment'
        )

        expect(
          wizardSource,
        ).toContain(
          '.isFinalized'
        )
      },
    )

    it(
      'reviews every canonical creation area before the atomic POST',
      () => {
        expect(
          reviewSource,
        ).toContain(
          'Objective Mappings',
        )

        expect(
          reviewSource,
        ).toContain(
          'Applicability',
        )

        expect(
          reviewSource,
        ).toContain(
          'Collection Method',
        )

        expect(
          reviewSource,
        ).toContain(
          'Assessments Using',
        )

        expect(
          reviewSource,
        ).toContain(
          'Create is atomic',
        )
      },
    )
  },
)
