import {
  describe,
  expect,
  it,
} from 'vitest'

import apiSource
  from '../../../../services/api/organizationArtifacts.ts?raw'

import detailSource
  from './ArtifactDetailWorkspacePage.tsx?raw'

import editorSource
  from './ArtifactDetailsRichTextWorkspace.tsx?raw'

import overviewSource
  from './ArtifactWorkspaceOverview.tsx?raw'

import viewerSource
  from '../../../../components/richtext/GovernedRichTextViewer.tsx?raw'

describe(
  'Organization Artifact governed rich text',
  () => {
    it(
      'exposes structured Artifact rich-text contracts',
      () => {
        expect(
          apiSource,
        ).toContain(
          'OrganizationArtifactRichTextDocument',
        )

        expect(
          apiSource,
        ).toContain(
          'OrganizationArtifactRichTextInput',
        )

        expect(
          apiSource,
        ).toContain(
          'richText?',
        )
      },
    )

    it(
      'uses expandable governed editors for all narrative fields',
      () => {
        expect(
          editorSource.match(
            /<GovernedRichTextEditor/g,
          ),
        ).toHaveLength(
          3,
        )

        for (
          const label
          of [
            'Description',
            'Collection Instructions',
            'Reviewer Guidance',
          ]
        ) {
          expect(
            editorSource,
          ).toContain(
            `label="${label}"`,
          )
        }

        expect(
          editorSource.match(
            /\bexpandable\b/g,
          )?.length ?? 0,
        ).toBeGreaterThanOrEqual(
          3,
        )
      },
    )

    it(
      'uses one explicit meaningful save boundary',
      () => {
        expect(
          editorSource,
        ).toContain(
          'Save Narrative Content',
        )

        expect(
          editorSource,
        ).toContain(
          'updateOrganizationArtifact',
        )

        expect(
          editorSource,
        ).not.toContain(
          'setTimeout(',
        )
      },
    )

    it(
      'mounts narrative editing in the canonical Details tab',
      () => {
        expect(
          detailSource,
        ).toContain(
          'ArtifactDetailsRichTextWorkspace',
        )

        expect(
          detailSource,
        ).toContain(
          'canMutateArtifact',
        )
      },
    )

    it(
      'renders structured content without arbitrary HTML injection',
      () => {
        expect(
          viewerSource,
        ).toContain(
          'EditorContent',
        )

        expect(
          viewerSource,
        ).not.toContain(
          'dangerouslySetInnerHTML',
        )

        expect(
          overviewSource,
        ).toContain(
          'GovernedRichTextViewer',
        )

        expect(
          overviewSource,
        ).toContain(
          '.richText',
        )
      },
    )
  },
)
