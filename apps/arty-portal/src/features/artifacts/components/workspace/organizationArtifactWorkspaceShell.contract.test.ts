import {
  describe,
  expect,
  it,
} from 'vitest'

import controlMappingsSource from './ArtifactControlMappingsShell.tsx?raw'
import detailSource from './ArtifactDetailWorkspacePage.tsx?raw'
import headerSource from './ArtifactWorkspaceHeader.tsx?raw'
import overviewSource from './ArtifactWorkspaceOverview.tsx?raw'
import assessmentPreviewSource from './ArtifactAssessmentUsagePreview.tsx?raw'
import routeSource from '../../models/artifactWorkspaceRouteModel.ts?raw'

describe(
  'Organization Artifact workspace shell',
  () => {
    it(
      'renders the canonical persistent header summary',
      () => {
        for (
          const label
          of [
            'Type',
            'Framework',
            'Collection Type',
            'Last Updated',
          ]
        ) {
          expect(
            headerSource,
          ).toContain(
            label,
          )
        }

        expect(
          headerSource,
        ).toContain(
          'artifact.name',
        )

        expect(
          detailSource,
        ).toContain(
          'ArtifactDetailWorkspaceHeaderPanel',
        )
      },
    )

    it(
      'defines all canonical Artifact workspace domains',
      () => {
        for (
          const tab
          of [
            'overview',
            'control-mappings',
            'assessments-using',
            'details',
            'versions',
            'automation',
            'history',
          ]
        ) {
          expect(
            routeSource,
          ).toContain(
            `'${tab}'`,
          )
        }
      },
    )

    it(
      'renders canonical counts in mapping and Assessment tabs',
      () => {
        expect(
          detailSource,
        ).toContain(
          'Control Mappings (${artifact.objectiveMappingCount})',
        )

        expect(
          detailSource,
        ).toContain(
          'Assessments Using (${artifact.assessmentUseCount})',
        )
      },
    )

    it(
      'makes Automation conditional on Automatic collection intent',
      () => {
        expect(
          routeSource,
        ).toMatch(
          /tab\s*!==\s*['"]automation['"]\s*\|\|\s*automatic/,
        )

        expect(
          detailSource,
        ).toMatch(
          /artifact\.collectionMethod\s*===\s*['"]Automatic['"]/,
        )
      },
    )

    it(
      'uses the canonical Detail projection for Overview instead of mutable counters',
      () => {
        expect(
          overviewSource,
        ).toContain(
          'artifact.objectiveMappingCount',
        )

        expect(
          overviewSource,
        ).toContain(
          'artifact.assessmentUseCount',
        )

        expect(
          overviewSource,
        ).toContain(
          'artifact.versionCount',
        )

        expect(
          overviewSource,
        ).toMatch(
          /props\.detail\s*\.objectiveMappings/,
        )

        expect(
          overviewSource,
        ).toMatch(
          /props\.detail\s*\.assessmentUses/,
        )
      },
    )

    it(
      'shows the required Overview information areas',
      () => {
        for (
          const label
          of [
            'Description',
            'Control Mappings',
            'Assessments Using',
            'Collection Instructions',
            'Reviewer Guidance',
            'Version Snapshot',
            'Recent Activity',
          ]
        ) {
          expect(
            overviewSource,
          ).toContain(
            label,
          )
        }
      },
    )

    it(
      'installs the governed Control Mappings workspace',
      () => {
        expect(
          detailSource,
        ).toContain(
          'ArtifactControlMappingsShell',
        )

        expect(
          controlMappingsSource,
        ).toContain(
          'OrganizationArtifactObjectiveMapping',
        )

        expect(
          controlMappingsSource,
        ).toContain(
          'mapping.mappingRationale',
        )

        expect(
          controlMappingsSource,
        ).toContain(
          'mapping.objectiveCode',
        )
      },
    )

    it(
      'delegates Assessment display metadata to the server-backed canonical preview',
      () => {
        expect(
          overviewSource,
        ).toContain(
          'ArtifactAssessmentUsagePreview',
        )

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
      'uses the canonical governance audit stream without manufacturing local activity',
      () => {
        expect(
          overviewSource,
        ).toContain(
          'ArtifactRecentActivityPreview',
        )

        expect(
          overviewSource,
        ).toContain(
          '.recentActivity',
        )

        expect(
          overviewSource,
        ).toContain(
          'Recent immutable Artifact activity from the canonical governance audit stream.',
        )

        expect(
          overviewSource,
        ).not.toContain(
          'const activity =',
        )

        expect(
          overviewSource,
        ).not.toContain(
          'fakeHistory',
        )

        expect(
          detailSource,
        ).toContain(
          'ArtifactHumanReadableHistoryWorkspace',
        )

        expect(
          detailSource,
        ).not.toContain(
          'does not fabricate timeline entries',
        )
      },
    )
  },
)
