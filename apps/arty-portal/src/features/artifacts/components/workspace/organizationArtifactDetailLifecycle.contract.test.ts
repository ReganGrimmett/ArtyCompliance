import {
  describe,
  expect,
  it,
} from 'vitest'

import detailSource from './ArtifactDetailWorkspacePage.tsx?raw'
import editFormSource from './OrganizationArtifactEditForm.tsx?raw'
import editPageSource from './ArtifactEditPage.tsx?raw'
import lifecycleSource from './OrganizationArtifactLifecycleDialog.tsx?raw'

describe(
  'Organization Artifact detail lifecycle',
  () => {
    it(
      'uses permission-based mutation boundaries',
      () => {
        expect(
          detailSource,
        ).toContain(
          'artyPermissions.artifactUpload',
        )

        expect(
          detailSource,
        ).toContain(
          'artifactGovernanceManage',
        )

        expect(
          detailSource,
        ).toContain(
          'hasPermission',
        )

        expect(
          detailSource,
        ).not.toContain(
          "role === 'Admin'",
        )
      },
    )

    it(
      'routes Edit to the dedicated canonical Artifact edit page',
      () => {
        expect(
          detailSource,
        ).toContain(
          '/edit',
        )

        expect(
          detailSource,
        ).toContain(
          'Edit Artifact',
        )

        expect(
          detailSource,
        ).not.toContain(
          'OrganizationArtifactEditDialog',
        )

        expect(
          detailSource,
        ).not.toContain(
          'editRequested',
        )

        expect(
          editPageSource,
        ).toContain(
          'OrganizationArtifactEditForm',
        )

        expect(
          editPageSource,
        ).toContain(
          'getOrganizationArtifact',
        )
      },
    )

    it(
      'provides Archive Restore and Delete on the canonical Artifact',
      () => {
        expect(
          detailSource,
        ).toContain(
          'archiveOrganizationArtifact',
        )

        expect(
          detailSource,
        ).toContain(
          'restoreOrganizationArtifact',
        )

        expect(
          detailSource,
        ).toContain(
          'deleteOrganizationArtifact',
        )

        expect(
          detailSource,
        ).toContain(
          'OrganizationArtifactLifecycleDialog',
        )
      },
    )

    it(
      'keeps archived Artifact records readable but non-editable',
      () => {
        expect(
          detailSource,
        ).toContain(
          '!artifact.isArchived',
        )

        expect(
          detailSource,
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

    it(
      'uses governed Artifact Types in the shared editor',
      () => {
        expect(
          editFormSource,
        ).toContain(
          'updateOrganizationArtifact',
        )

        expect(
          editFormSource,
        ).toContain(
          'ArtifactTypeSettingsService',
        )

        expect(
          editFormSource,
        ).toContain(
          'listArtifactTypes',
        )

        expect(
          editFormSource,
        ).toContain(
          'type.stableKey',
        )

        expect(
          editFormSource,
        ).not.toContain(
          '<MenuItem value="Policy">',
        )

        expect(
          editFormSource,
        ).not.toContain(
          '<MenuItem value="Report">',
        )
      },
    )

    it(
      'keeps Automation execution binding outside generic Artifact editing',
      () => {
        expect(
          editFormSource,
        ).toContain(
          'Artifact Automation workspace',
        )

        expect(
          editFormSource,
        ).not.toContain(
          'Schedule Expression',
        )

        expect(
          editFormSource,
        ).not.toContain(
          'Artimation Version',
        )

        expect(
          editFormSource,
        ).not.toContain(
          'Integration Connection',
        )
      },
    )

    it(
      'requires a reason for Delete and distinguishes it from Archive',
      () => {
        expect(
          lifecycleSource,
        ).toContain(
          'A deletion reason is required.',
        )

        expect(
          lifecycleSource,
        ).toContain(
          'recoverable governance tombstone',
        )

        expect(
          lifecycleSource,
        ).toContain(
          'Archive is reversible',
        )

        expect(
          lifecycleSource,
        ).toContain(
          'active Assessment association',
        )
      },
    )
  },
)
