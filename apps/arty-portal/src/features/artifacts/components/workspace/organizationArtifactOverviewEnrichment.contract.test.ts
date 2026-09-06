import {
  describe,
  expect,
  it,
} from 'vitest'

import apiSource from '../../../../services/api/organizationArtifacts.ts?raw'
import overviewSource from './ArtifactWorkspaceOverview.tsx?raw'
import assessmentPreviewSource from './ArtifactAssessmentUsagePreview.tsx?raw'
import activityPreviewSource from './ArtifactRecentActivityPreview.tsx?raw'

describe(
  'Organization Artifact Overview enrichment',
  () => {
    it(
      'projects canonical Assessment display metadata',
      () => {
        for (
          const marker
          of [
            'assessmentName',
            'assessmentType',
            'assessmentStatus',
            'artifactDueDate',
            'lastActivityAtUtc',
          ]
        ) {
          expect(
            apiSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'renders real Assessment metadata instead of numbered placeholders',
      () => {
        expect(
          assessmentPreviewSource,
        ).toContain(
          'usage.assessmentName',
        )

        expect(
          assessmentPreviewSource,
        ).toContain(
          'usage.assessmentType',
        )

        expect(
          assessmentPreviewSource,
        ).toContain(
          'usage.assessmentStatus',
        )

        expect(
          assessmentPreviewSource,
        ).not.toContain(
          'Linked Assessment {index + 1}',
        )
      },
    )

    it(
      'limits Overview Assessment previews to five active relationships',
      () => {
        expect(
          assessmentPreviewSource,
        ).toContain(
          'usage.isActive',
        )

        expect(
          assessmentPreviewSource,
        ).toMatch(
          /\.slice\(\s*0,\s*5,/,
        )
      },
    )

    it(
      'deep links Assessment previews to the canonical Assessment workspace',
      () => {
        expect(
          assessmentPreviewSource,
        ).toContain(
          '/assessments/${encodeURIComponent(',
        )

        expect(
          assessmentPreviewSource,
        ).toContain(
          'View Assessment',
        )
      },
    )

    it(
      'uses server-backed immutable recent activity',
      () => {
        expect(
          apiSource,
        ).toContain(
          'OrganizationArtifactRecentActivity',
        )

        expect(
          overviewSource,
        ).toContain(
          '.recentActivity',
        )

        expect(
          overviewSource,
        ).toContain(
          'ArtifactRecentActivityPreview',
        )
      },
    )

    it(
      'does not synthesize Overview activity from Artifact timestamps',
      () => {
        expect(
          overviewSource,
        ).not.toContain(
          'const activity =',
        )

        expect(
          overviewSource,
        ).not.toContain(
          '`created:${artifact.createdAtUtc}`',
        )

        expect(
          overviewSource,
        ).not.toContain(
          '`updated:${artifact.updatedAtUtc}`',
        )
      },
    )

    it(
      'provides human-readable lifecycle and relationship activity labels',
      () => {
        for (
          const label
          of [
            'Artifact created',
            'Artifact updated',
            'Artifact archived',
            'Artifact restored',
            'Artifact duplicated',
            'Applicability updated',
            'Linked to Assessment',
          ]
        ) {
          expect(
            activityPreviewSource,
          ).toContain(
            label,
          )
        }
      },
    )

    it(
      'keeps technical audit payloads out of the Overview preview',
      () => {
        expect(
          activityPreviewSource,
        ).not.toContain(
          'event.userId',
        )

        expect(
          activityPreviewSource,
        ).not.toContain(
          'event.actorOrganizationId',
        )

        expect(
          activityPreviewSource,
        ).not.toContain(
          'DetailsJson',
        )

        expect(
          activityPreviewSource,
        ).not.toContain(
          'detailsJson',
        )
      },
    )

    it(
      'summarizes mappings by canonical Domain or Family snapshots',
      () => {
        expect(
          overviewSource,
        ).toContain(
          'Domain / Family',
        )

        expect(
          overviewSource,
        ).toContain(
          'mapping.domainTitle',
        )
      },
    )
  },
)
