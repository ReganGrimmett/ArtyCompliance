import {
  describe,
  expect,
  it,
} from 'vitest'

import panelSource from './ArtifactDetailWorkspaceHeaderPanel.tsx?raw'
import headerSource from './ArtifactWorkspaceHeader.tsx?raw'
import navigationSource from './ArtifactDetailWorkspaceNavigation.tsx?raw'
import pageSource from './ArtifactDetailWorkspacePage.tsx?raw'

describe(
  'Artifact detail workspace enterprise chrome',
  () => {
    it(
      'composes the enterprise identity and navigation surfaces in the canonical detail page',
      () => {
        expect(
          pageSource,
        ).toContain(
          'ArtifactDetailWorkspaceHeaderPanel',
        )

        expect(
          pageSource,
        ).toContain(
          'ArtifactDetailWorkspaceNavigation',
        )

        expect(
          pageSource,
        ).not.toContain(
          "import ArtifactWorkspaceHeader from './ArtifactWorkspaceHeader'",
        )
      },
    )

    it(
      'preserves the established ArtifactWorkspaceHeader as the identity authority',
      () => {
        expect(
          panelSource,
        ).toContain(
          'ArtifactWorkspaceHeader',
        )

        expect(
          panelSource,
        ).toContain(
          'artifact={',
        )
      },
    )

    it(
      'uses the shared lifecycle presentation instead of duplicating lifecycle rules',
      () => {
        expect(
          headerSource,
        ).toContain(
          'resolveArtifactLifecyclePresentation',
        )

        for (
          const expression
          of [
            /artifact\s*\.\s*status/,
            /artifact\s*\.\s*isArchived/,
            /artifact\s*\.\s*isDeleted/,
          ]
        ) {
          expect(
            headerSource,
          ).toMatch(
            expression,
          )
        }
      },
    )

    it(
      'shows canonical Artifact context without creating another data authority',
      () => {
        for (
          const marker
          of [
            'Artifact lifecycle:',
            'Type',
            'Collection',
            'Framework',
            'Objective Mappings',
            'Assessments Using',
          ]
        ) {
          expect(
            headerSource,
          ).toContain(
            marker,
          )
        }

        expect(
          headerSource,
        ).toMatch(
          /artifact\s*\.\s*objectiveMappingCount/,
        )

        expect(
          headerSource,
        ).toMatch(
          /artifact\s*\.\s*assessmentUseCount/,
        )

        expect(
          headerSource,
        ).not.toContain(
          'getOrganizationArtifact',
        )

        expect(
          headerSource,
        ).not.toContain(
          'apiClient',
        )
      },
    )

    it(
      'keeps responsive scrollable accessible workspace tabs',
      () => {
        for (
          const marker
          of [
            'aria-label="Artifact workspace sections"',
            'aria-label="Artifact workspace navigation"',
            'variant="scrollable"',
            'scrollButtons="auto"',
            'allowScrollButtonsMobile',
            'textTransform:',
            "'none'",
          ]
        ) {
          expect(
            navigationSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'keeps canonical query-backed workspace routing in the detail page',
      () => {
        for (
          const marker
          of [
            'buildArtifactWorkspaceRoute',
            'resolveArtifactWorkspaceTab',
            'getArtifactWorkspaceTabs',
            'selectTab',
            'replace:',
          ]
        ) {
          expect(
            pageSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'preserves governed lifecycle and conditional Automation boundaries',
      () => {
        for (
          const marker
          of [
            'canMutateArtifact',
            'canGovernArtifact',
            'artifact.isArchived',
            'artifact.isDeleted',
            "'automation'",
            "'Automatic'",
            'OrganizationArtifactLifecycleDialog',
            'ArtifactDetailsRichTextWorkspace',
            'ArtifactControlMappingsShell',
            'ArtifactAssessmentsUsingWorkspace',
          ]
        ) {
          expect(
            pageSource,
          ).toContain(
            marker,
          )
        }
      },
    )
  },
)
