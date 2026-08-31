import {
  describe,
  expect,
  it,
} from 'vitest'

import sectionSource
  from '../components/workspace/AssessmentWorkspaceSection.ts?raw'

import workspaceMetadataSource
  from './assessmentWorkspaceModel.ts?raw'

import legacyNavigationSource
  from './assessmentWorkspaceNavigation.ts?raw'

import recordFocusSource
  from '../components/workspace/AssessmentWorkspaceRecordFocus.contract.test.ts?raw'

import contextNavigationSource
  from './assessmentArtifactContextNavigation.ts?raw'

describe(
  'Assessment Artifact route reconciliation',
  () => {
    it(
      'uses Artifacts / Evidence as the Assessment user-facing label',
      () => {
        expect(
          sectionSource,
        ).toContain(
          'Artifacts / Evidence',
        )

        expect(
          workspaceMetadataSource,
        ).toContain(
          'Artifacts / Evidence',
        )

        expect(
          legacyNavigationSource,
        ).toContain(
          'Artifacts / Evidence',
        )
      },
    )

    it(
      'retains evidence as the single internal Assessment section',
      () => {
        expect(
          sectionSource,
        ).toContain(
          '| "evidence"',
        )

        expect(
          contextNavigationSource,
        ).toContain(
          "section: 'evidence'",
        )

        expect(
          sectionSource,
        ).not.toContain(
          '| "artifacts"',
        )
      },
    )

    it(
      'retains the established exact Artifact record-focus mechanism',
      () => {
        for (
          const marker of [
            'initialArtifactId',
            "focus?.section === 'evidence'",
            'appliedInitialArtifactIdRef',
            'artifact.id ===',
            'setSelectedArtifact',
          ]
        ) {
          expect(
            recordFocusSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'does not create state-specific Artifact navigation destinations',
      () => {
        for (
          const forbidden of [
            'Needs Evidence',
            'Under Review',
            'Update Requested',
            'Accepted Artifacts',
          ]
        ) {
          expect(
            sectionSource,
          ).not.toContain(
            forbidden,
          )
        }
      },
    )
  },
)