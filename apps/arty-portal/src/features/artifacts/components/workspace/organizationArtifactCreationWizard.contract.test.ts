import {
  describe,
  expect,
  it,
} from 'vitest'

import wizardSource from './creation/OrganizationArtifactCreationWizard.tsx?raw'
import mappingsSource from './creation/OrganizationArtifactMappingsStep.tsx?raw'
import applicabilitySource from './creation/OrganizationArtifactApplicabilityStep.tsx?raw'
import collectionSource from './creation/OrganizationArtifactCollectionStep.tsx?raw'
import reviewSource from './creation/OrganizationArtifactReviewStep.tsx?raw'

describe(
  'Organization Artifact canonical creation wizard',
  () => {
    it(
      'implements only creation-owned workflow steps',
      () => {
        for (
          const marker
          of [
            'Basic Details',
            'Framework & Objectives',
            'Applicability',
            'Collection',
            'Review & Create',
          ]
        ) {
          expect(
            wizardSource,
          ).toContain(
            marker,
          )
        }

        expect(
          wizardSource,
        ).not.toContain(
          'Assessments Using',
        )
      },
    )

    it(
      'loads governed Artifact Types, Frameworks, and applicability configuration',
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
        ).not.toContain(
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
          'frameworkNodeId:',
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
      'treats Automatic as creation intent and hands implementation to Automation',
      () => {
        expect(
          collectionSource,
        ).toContain(
          'Automatic'
        )

        expect(
          collectionSource,
        ).toContain(
          'Automation workspace'
        )

        expect(
          collectionSource,
        ).toContain(
          'technical execution details'
        )

        expect(
          collectionSource,
        ).not.toContain(
          'Schedule Expression'
        )
      },
    )

    it(
      'does not manufacture Assessment usage during Artifact creation',
      () => {
        expect(
          wizardSource,
        ).not.toContain(
          'AssessmentSummary'
        )

        expect(
          wizardSource,
        ).not.toContain(
          'assessmentIds'
        )

        expect(
          reviewSource,
        ).not.toContain(
          'Assessments Using'
        )
      },
    )

    it(
      'reviews canonical creation state before the atomic POST',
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
          wizardSource,
        ).toContain(
          'createOrganizationArtifact',
        )
      },
    )
  },
)
