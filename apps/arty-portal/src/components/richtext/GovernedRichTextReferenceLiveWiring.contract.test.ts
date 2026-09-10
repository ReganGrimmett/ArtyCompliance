import {
  describe,
  expect,
  it,
} from 'vitest'

import apiSource
  from '../../services/api/governedRichTextReferences.ts?raw'

import contextSource
  from './GovernedRichTextReferenceContext.ts?raw'

import navigationSource
  from './GovernedRichTextReferenceNavigation.ts?raw'

import pickerSource
  from './GovernedRichTextReferencePicker.tsx?raw'

import editorSource
  from './GovernedRichTextEditor.tsx?raw'

import extensionSource
  from './GovernedRichTextReferenceExtension.ts?raw'

import artifactDetailsSource
  from '../../features/artifacts/components/workspace/ArtifactDetailsRichTextWorkspace.tsx?raw'

import artifactOverviewSource
  from '../../features/artifacts/components/workspace/ArtifactWorkspaceOverview.tsx?raw'

import assessmentWrapperSource
  from '../../features/assessments/components/workspace/AssessmentObjectiveRichTextEditor.tsx?raw'

import assessmentWorkspaceSource
  from '../../features/assessments/components/workspace/AssessmentObjectiveWorkspace.tsx?raw'

describe(
  'live governed Arty rich-text references',
  () => {
    it(
      'calls the authenticated organization-scoped search and resolve endpoints',
      () => {
        expect(
          apiSource,
        ).toContain(
          '/rich-text/references',
        )

        expect(
          apiSource,
        ).toContain(
          '/search',
        )

        expect(
          apiSource,
        ).toContain(
          '/resolve',
        )

        for (
          const marker
          of [
            'targetTypes',
            'currentAssessmentId',
            'take:',
            'signal',
            'displayLabel',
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
      'builds one reusable context from authorized search callbacks',
      () => {
        expect(
          contextSource,
        ).toContain(
          'createGovernedRichTextReferenceContext',
        )

        expect(
          contextSource,
        ).toContain(
          'searchGovernedRichTextReferences',
        )

        expect(
          contextSource,
        ).toContain(
          'searchTargets:',
        )

        expect(
          contextSource,
        ).toContain(
          'recentTargets:',
        )
      },
    )

    it(
      'keeps recent-object discovery category-safe',
      () => {
        expect(
          pickerSource,
        ).toContain(
          'const useRecent =',
        )

        expect(
          pickerSource,
        ).toContain(
          '!activeCategory',
        )

        expect(
          pickerSource,
        ).toContain(
          '.targetTypes',
        )
      },
    )

    it(
      'keeps API-only metadata out of persisted reference attributes',
      () => {
        for (
          const marker
          of [
            'assessmentId?:',
            'status?:',
            'updatedAtUtc?:',
          ]
        ) {
          expect(
            extensionSource,
          ).toContain(
            marker,
          )
        }

        const persistedAttrs =
          extensionSource.match(
            /function attrsFromTarget[\s\S]*?function targetFromElement/,
          )?.[0] ??
          ''

        expect(
          persistedAttrs,
        ).not.toContain(
          'assessmentId:',
        )

        expect(
          persistedAttrs,
        ).not.toContain(
          'status:',
        )

        expect(
          persistedAttrs,
        ).not.toContain(
          'updatedAtUtc:',
        )
      },
    )

    it(
      'wires all Artifact narrative editors and viewers to the live context',
      () => {
        expect(
          artifactDetailsSource.match(
            /referenceContext=\{\s*referenceContext\s*\}/g,
          ),
        ).toHaveLength(
          6,
        )

        expect(
          artifactOverviewSource.match(
            /referenceContext=\{\s*referenceContext\s*\}/g,
          ),
        ).toHaveLength(
          3,
        )

        expect(
          artifactDetailsSource,
        ).toContain(
          'createGovernedRichTextReferenceContext',
        )

        expect(
          artifactOverviewSource,
        ).toContain(
          'openGovernedRichTextReferenceTarget',
        )
      },
    )

    it(
      'scopes every Objective narrative editor to the current Assessment',
      () => {
        expect(
          assessmentWrapperSource,
        ).toContain(
          'currentAssessmentId:',
        )

        expect(
          assessmentWrapperSource,
        ).toContain(
          'props.assessmentId',
        )

        expect(
          assessmentWrapperSource,
        ).toContain(
          'referenceContext={',
        )

        expect(
          assessmentWorkspaceSource.match(
            /<AssessmentObjectiveRichTextEditor/g,
          ),
        ).toHaveLength(
          4,
        )

        expect(
          assessmentWorkspaceSource.match(
            /organizationId=\{/g,
          )?.length ??
          0,
        ).toBeGreaterThanOrEqual(
          4,
        )

        expect(
          assessmentWorkspaceSource.match(
            /assessmentId=\{/g,
          )?.length ??
          0,
        ).toBeGreaterThanOrEqual(
          4,
        )
      },
    )

    it(
      'makes disabled governed editors behave as reference-aware read-only surfaces',
      () => {
        expect(
          editorSource,
        ).toContain(
          "disabled\n                    ? 'view'\n                    : 'edit'",
        )
      },
    )

    it(
      'publishes an interceptable contextual-open event before safe route fallback',
      () => {
        expect(
          navigationSource,
        ).toContain(
          'arty:rich-text-reference-open',
        )

        expect(
          navigationSource,
        ).toContain(
          'cancelable:',
        )

        expect(
          navigationSource,
        ).toContain(
          'window.dispatchEvent',
        )

        for (
          const route
          of [
            '/artifacts/',
            '/assessments/',
            '/findings/',
            '/poam',
            '/frameworks/workspace',
          ]
        ) {
          expect(
            navigationSource,
          ).toContain(
            route,
          )
        }

        expect(
          navigationSource,
        ).not.toContain(
          'browserUrl',
        )
      },
    )
  },
)
