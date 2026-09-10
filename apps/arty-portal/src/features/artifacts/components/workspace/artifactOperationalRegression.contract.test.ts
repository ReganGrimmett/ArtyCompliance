// Step 237H: Artifact operational regression contracts.

import {
  describe,
  expect,
  it,
} from 'vitest'

import apiSource from '../../../../services/api/organizationArtifacts.ts?raw'
import detailSource from './ArtifactDetailWorkspacePage.tsx?raw'
import landingSource from './ArtifactInventoryLandingSummary.tsx?raw'
import reviewSource from './ArtifactOrganizationReviewActions.tsx?raw'
import versionsSource from './ArtifactVersionHistoryWorkspace.tsx?raw'
import workspaceSource from './ArtifactWorkspaceExperience.tsx?raw'

describe(
  'Artifact operational regression restoration',
  () => {
    it(
      'renders the authoritative four main Artifact widgets',
      () => {
        for (
          const label
          of [
            'Total Artifacts',
            'Active Artifacts',
            'Draft Artifacts',
            'Change Requested',
          ]
        ) {
          expect(
            landingSource,
          ).toContain(
            label,
          )
        }

        expect(
          landingSource,
        ).not.toContain(
          'Current Page',
        )

        expect(
          landingSource,
        ).not.toContain(
          'Presentation',
        )

        expect(
          landingSource,
        ).not.toContain(
          'Query State',
        )
      },
    )

    it(
      'loads operational widget counts from a separate server summary',
      () => {
        expect(
          apiSource,
        ).toContain(
          'getOrganizationArtifactLibrarySummary',
        )

        expect(
          workspaceSource,
        ).toContain(
          'summaryResult',
        )

        expect(
          workspaceSource,
        ).toContain(
          'setArtifactSummary',
        )

        expect(
          workspaceSource,
        ).toContain(
          'artifactSummary',
        )
      },
    )

    it(
      'supports resubmission approval decline and additional change requests',
      () => {
        for (
          const marker
          of [
            'Send to Review',
            'Resubmit for Review',
            'Request Changes',
            'Decline',
            'Approve',
            "'Changes Requested'",
            "'In Review'",
          ]
        ) {
          expect(
            reviewSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'wires explicit Organization Artifact review API actions',
      () => {
        for (
          const marker
          of [
            "'review'",
            "'request-changes'",
            "'reject'",
            "'approve'",
            'transitionOrganizationArtifactLifecycle',
          ]
        ) {
          expect(
            apiSource,
          ).toContain(
            marker,
          )
        }

        expect(
          detailSource,
        ).toContain(
          'ArtifactOrganizationReviewActions',
        )
      },
    )

    it(
      'uses real Organization-scoped version history',
      () => {
        expect(
          detailSource,
        ).toContain(
          'ArtifactVersionHistoryWorkspace',
        )

        expect(
          versionsSource,
        ).toContain(
          'listOrganizationArtifactVersions',
        )

        expect(
          versionsSource,
        ).toContain(
          'Organization Artifact version history',
        )

        expect(
          detailSource,
        ).not.toContain(
          'Full version history is completed later in Step 236L.',
        )
      },
    )

    it(
      'does not expose physical storage object keys in version history UI',
      () => {
        expect(
          versionsSource,
        ).not.toContain(
          'storageObjectKey',
        )
      },
    )
  },
)
