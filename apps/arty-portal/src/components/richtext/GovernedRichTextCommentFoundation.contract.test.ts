import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  governedRichTextCommentBaseRoute,
  governedRichTextCommentThreadRoute,
  maximumGovernedRichTextAnchorTextLength,
  maximumGovernedRichTextCommentBodyLength,
} from '../../services/api/governedRichTextComments'

import apiSource
  from '../../services/api/governedRichTextComments.ts?raw'

import extensionSource
  from './GovernedRichTextCommentExtension.ts?raw'

describe(
  'Governed rich-text collaboration frontend foundation',
  () => {
    it(
      'matches canonical collaboration limits',
      () => {
        expect(
          maximumGovernedRichTextAnchorTextLength,
        ).toBe(
          2000,
        )

        expect(
          maximumGovernedRichTextCommentBodyLength,
        ).toBe(
          12000,
        )
      },
    )

    it(
      'builds the exact Artifact collaboration route',
      () => {
        expect(
          governedRichTextCommentBaseRoute({
            resourceType:
              'ArtifactNarrative',
            organizationId:
              'org-id',
            artifactId:
              'artifact-id',
            fieldKey:
              'Description',
            canCollaborate:
              true,
            canAnchor:
              true,
          }),
        ).toBe(
          '/api/organizations/org-id/artifacts/library/artifact-id/rich-text-comments/Description',
        )
      },
    )

    it(
      'builds the exact Assessment Objective collaboration route',
      () => {
        expect(
          governedRichTextCommentBaseRoute({
            resourceType:
              'AssessmentObjectiveNarrative',
            organizationId:
              'org-id',
            assessmentId:
              'assessment-id',
            assessmentNodeId:
              'node-id',
            fieldKey:
              'ImplementationStatement',
            canCollaborate:
              true,
            canAnchor:
              true,
          }),
        ).toBe(
          '/api/organizations/org-id/assessments/assessment-id/execution/nodes/node-id/objective/rich-text-comments/ImplementationStatement',
        )
      },
    )

    it(
      'builds thread identity beneath the canonical resource route',
      () => {
        expect(
          governedRichTextCommentThreadRoute(
            {
              resourceType:
                'ArtifactNarrative',
              organizationId:
                'org-id',
              artifactId:
                'artifact-id',
              fieldKey:
                'ReviewerGuidance',
              canCollaborate:
                true,
              canAnchor:
                false,
            },
            'thread-id',
          ),
        ).toBe(
          '/api/organizations/org-id/artifacts/library/artifact-id/rich-text-comments/ReviewerGuidance/threads/thread-id',
        )
      },
    )

    it(
      'exposes exactly the six authorized collaboration fields',
      () => {
        for (
          const field
          of [
            "'Description'",
            "'CollectionInstructions'",
            "'ReviewerGuidance'",
            "'ImplementationStatement'",
            "'SummaryNotes'",
            "'C3PaoAssessmentNotes'",
          ]
        ) {
          expect(
            apiSource,
          ).toContain(
            field,
          )
        }

        expect(
          apiSource,
        ).not.toContain(
          "'ProviderInternalNotes'",
        )

        expect(
          apiSource,
        ).not.toContain(
          "'AssessorNotes'",
        )
      },
    )

    it(
      'uses concurrency for reply resolve and reopen without delete',
      () => {
        expect(
          apiSource,
        ).toContain(
          'expectedConcurrencyToken',
        )

        expect(
          apiSource,
        ).toContain(
          '/replies',
        )

        expect(
          apiSource,
        ).toContain(
          "'resolve'",
        )

        expect(
          apiSource,
        ).toContain(
          "'reopen'",
        )

        expect(
          apiSource,
        ).not.toContain(
          'apiClient.delete',
        )
      },
    )

    it(
      'persists only thread identity on the comment anchor mark',
      () => {
        expect(
          extensionSource,
        ).toContain(
          "name:\n      'artyCommentAnchor'",
        )

        expect(
          extensionSource,
        ).toContain(
          'threadId: {',
        )

        expect(
          extensionSource,
        ).toContain(
          'data-arty-comment-anchor',
        )
      },
    )

    it(
      'does not persist ProseMirror positions in the comment anchor',
      () => {
        for (
          const forbidden
          of [
            'anchorFrom',
            'anchorTo',
            'fromPosition',
            'toPosition',
            'ProseMirrorPosition',
            'ResolvedPosition',
          ]
        ) {
          expect(
            extensionSource,
          ).not.toContain(
            forbidden,
          )
        }
      },
    )
  },
)
