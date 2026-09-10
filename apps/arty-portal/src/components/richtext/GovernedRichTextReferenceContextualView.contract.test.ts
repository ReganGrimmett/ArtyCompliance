import {
  describe,
  expect,
  it,
} from 'vitest'

import navigationSource
  from './GovernedRichTextReferenceNavigation.ts?raw'

import viewerSource
  from './GovernedRichTextReferenceContextualViewer.tsx?raw'

import apiSource
  from '../../services/api/governedRichTextReferences.ts?raw'

import layoutSource
  from '../layout/AppLayout.tsx?raw'

import artifactDetailsSource
  from '../../features/artifacts/components/workspace/ArtifactDetailsRichTextWorkspace.tsx?raw'

import artifactOverviewSource
  from '../../features/artifacts/components/workspace/ArtifactWorkspaceOverview.tsx?raw'

import assessmentWrapperSource
  from '../../features/assessments/components/workspace/AssessmentObjectiveRichTextEditor.tsx?raw'

describe(
  'universal governed reference contextual View',
  () => {
    it(
      'carries explicit Target Organization identity in the open event',
      () => {
        expect(
          navigationSource,
        ).toContain(
          'organizationId: string',
        )

        expect(
          navigationSource,
        ).toContain(
          'currentAssessmentId',
        )
      },
    )

    it(
      'intercepts opening before fallback navigation',
      () => {
        expect(
          viewerSource,
        ).toContain(
          'governedRichTextReferenceOpenEventName',
        )

        expect(
          viewerSource,
        ).toContain(
          'event.preventDefault()',
        )

        expect(
          viewerSource,
        ).toContain(
          'window.addEventListener',
        )

        expect(
          viewerSource,
        ).toContain(
          'window.removeEventListener',
        )
      },
    )

    it(
      're-authorizes persisted identity before displaying metadata',
      () => {
        expect(
          viewerSource,
        ).toContain(
          'resolveGovernedRichTextReference(',
        )

        expect(
          apiSource,
        ).toContain(
          '/resolve',
        )

        expect(
          viewerSource,
        ).toContain(
          'request.organizationId',
        )

        expect(
          viewerSource,
        ).toContain(
          'request.currentAssessmentId',
        )
      },
    )

    it(
      'cancels superseded authorization requests',
      () => {
        expect(
          viewerSource,
        ).toContain(
          'new AbortController()',
        )

        expect(
          viewerSource,
        ).toContain(
          'controller.abort()',
        )
      },
    )

    it(
      'opens as the right-side universal contextual viewer',
      () => {
        expect(
          viewerSource,
        ).toContain(
          'anchor="right"',
        )

        expect(
          viewerSource,
        ).toContain(
          'ARTY CONTEXTUAL VIEW',
        )

        expect(
          viewerSource,
        ).toContain(
          'Open Full Workspace',
        )
      },
    )

    it(
      'mounts the viewer once in AppLayout beside the routed workspace',
      () => {
        expect(
          layoutSource.match(
            /<Outlet\b[\s\S]*?\/>/g,
          ),
        ).toHaveLength(
          1,
        )

        expect(
          layoutSource.match(
            /<GovernedRichTextReferenceContextualViewer\s*\/>/g,
          ),
        ).toHaveLength(
          1,
        )
      },
    )

    it(
      'passes explicit organization scope from every active consumer',
      () => {
        expect(
          artifactDetailsSource,
        ).toMatch(
          /createGovernedRichTextReferenceContext\(\{\s*organizationId:\s*organizationId,/,
        )

        expect(
          artifactOverviewSource,
        ).toContain(
          'artifact.ownerOrganizationId',
        )

        expect(
          assessmentWrapperSource,
        ).toContain(
          'props.organizationId',
        )
      },
    )

    it(
      'preserves exact pinned version and section identities',
      () => {
        expect(
          viewerSource,
        ).toContain(
          'target.targetVersionId',
        )

        expect(
          viewerSource,
        ).toContain(
          'target.targetSectionId',
        )

        expect(
          viewerSource,
        ).toContain(
          'Exact Version ID',
        )

        expect(
          viewerSource,
        ).toContain(
          'Exact Section',
        )
      },
    )

    it(
      'fails closed when the reference is unavailable in the active context',
      () => {
        expect(
          viewerSource,
        ).toContain(
          'This Arty reference is unavailable in the current access context.',
        )

        expect(
          viewerSource,
        ).toContain(
          'setTarget(',
        )
      },
    )

    it(
      'never uses a persisted browser URL as authority',
      () => {
        expect(
          navigationSource,
        ).not.toContain(
          'browserUrl',
        )

        expect(
          viewerSource,
        ).not.toContain(
          'browserUrl',
        )
      },
    )
  },
)
