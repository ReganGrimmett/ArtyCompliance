import {
  describe,
  expect,
  it,
} from 'vitest'

import routerSource from '../../../../app/router.tsx?raw'
import detailSource from './ArtifactDetailWorkspacePage.tsx?raw'
import editPageSource from './ArtifactEditPage.tsx?raw'
import editFormSource from './OrganizationArtifactEditForm.tsx?raw'
import dialogSource from './OrganizationArtifactEditDialog.tsx?raw'
import workspaceSource from './ArtifactWorkspaceExperience.tsx?raw'

describe(
  'Organization Artifact dedicated edit route',
  () => {
    it(
      'registers the canonical edit route behind Artifact Upload permission',
      () => {
        expect(
          routerSource,
        ).toMatch(
          /path:\s*['"]artifacts\/:artifactId\/edit['"][\s\S]*?artyPermissions\.artifactUpload[\s\S]*?<ArtifactEditPage\s*\/>/,
        )
      },
    )

    it(
      'loads the canonical Organization Artifact before editing',
      () => {
        expect(
          editPageSource,
        ).toContain(
          'getOrganizationArtifact',
        )

        expect(
          editPageSource,
        ).toContain(
          'targetOrganizationId',
        )

        expect(
          editPageSource,
        ).toContain(
          'artifactId',
        )
      },
    )

    it(
      'shares one canonical edit form between page and dialog surfaces',
      () => {
        expect(
          editPageSource,
        ).toContain(
          'OrganizationArtifactEditForm',
        )

        expect(
          dialogSource,
        ).toContain(
          'OrganizationArtifactEditForm',
        )

        expect(
          editFormSource,
        ).toContain(
          'updateOrganizationArtifact',
        )

        expect(
          dialogSource,
        ).not.toContain(
          'updateOrganizationArtifact',
        )
      },
    )

    it(
      'routes detail-header Edit to the dedicated page',
      () => {
        expect(
          detailSource,
        ).toContain(
          '/edit',
        )

        expect(
          detailSource,
        ).not.toContain(
          'editRequested',
        )

        expect(
          detailSource,
        ).not.toContain(
          'OrganizationArtifactEditDialog',
        )
      },
    )

    it(
      'routes inventory Edit to the same dedicated page',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          '/edit',
        )

        expect(
          workspaceSource,
        ).not.toContain(
          '&edit=true',
        )

        expect(
          workspaceSource,
        ).not.toContain(
          '/artifacts/create?definitionId=',
        )
      },
    )

    it(
      'fails closed for archived Artifacts on the edit page',
      () => {
        expect(
          editPageSource,
        ).toContain(
          'artifact.isArchived',
        )

        expect(
          editPageSource,
        ).toContain(
          'Archived Artifacts are read-only',
        )

        expect(
          editPageSource,
        ).toContain(
          '!artifact.isArchived',
        )
      },
    )
  },
)
