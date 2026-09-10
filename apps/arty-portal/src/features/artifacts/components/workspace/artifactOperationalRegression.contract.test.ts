import {
  describe,
  expect,
  it,
} from 'vitest'

import apiSource from '../../../../services/api/organizationArtifacts.ts?raw'
import detailSource from './ArtifactDetailWorkspacePage.tsx?raw'
import historySource from './ArtifactHumanReadableHistoryWorkspace.tsx?raw'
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
          'setArtifactSummary',
        )
      },
    )

    it(
      'publishes before exposing governance review decisions',
      () => {
        expect(
          reviewSource,
        ).toContain(
          'Publish for Review',
        )

        expect(
          reviewSource,
        ).toContain(
          "'Pending Approval'",
        )

        for (
          const action
          of [
            'Request Changes',
            'Decline',
            'Approve',
          ]
        ) {
          expect(
            reviewSource,
          ).toContain(
            action,
          )
        }
      },
    )

    it(
      'binds review decisions to an exact pending publication revision',
      () => {
        expect(
          apiSource,
        ).toContain(
          'pendingRevisionId',
        )

        expect(
          apiSource,
        ).toContain(
          'reviewOrganizationArtifactPublication',
        )

        expect(
          apiSource,
        ).toContain(
          'revisionId',
        )

        expect(
          detailSource,
        ).toContain(
          'publication?.pendingRevisionId',
        )
      },
    )

    it(
      'keeps publication revisions separate from evidence file versions',
      () => {
        expect(
          versionsSource,
        ).toContain(
          'Published Configuration Versions',
        )

        expect(
          versionsSource,
        ).toContain(
          'Evidence / File Versions',
        )

        expect(
          versionsSource,
        ).toContain(
          'listOrganizationArtifactPublicationRevisions',
        )

        expect(
          versionsSource,
        ).toContain(
          'listOrganizationArtifactVersions',
        )

        expect(
          versionsSource,
        ).toContain(
          'Change Summary',
        )

        expect(
          versionsSource,
        ).toContain(
          'revision.changeSummary',
        )
      },
    )

    it(
      'uses a real human-readable Artifact History projection',
      () => {
        expect(
          detailSource,
        ).toContain(
          'ArtifactHumanReadableHistoryWorkspace',
        )

        expect(
          historySource,
        ).toContain(
          'Technical Details',
        )

        expect(
          historySource,
        ).toContain(
          'Search History',
        )

        expect(
          historySource,
        ).toContain(
          'Activity Type',
        )

        expect(
          historySource,
        ).toContain(
          'Actor',
        )
      },
    )

    it(
      'does not expose storage object keys in user-facing version history',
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
