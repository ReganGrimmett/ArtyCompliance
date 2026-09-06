import {
  describe,
  expect,
  it,
} from 'vitest'

import apiSource from '../../../../services/api/organizationArtifacts.ts?raw'
import actionsSource from './ArtifactInventoryActions.tsx?raw'
import cardSource from './ArtifactInventoryCard.tsx?raw'
import detailSource from './ArtifactDetailWorkspacePage.tsx?raw'
import dialogSource from './OrganizationArtifactDuplicateDialog.tsx?raw'
import workspaceSource from './ArtifactWorkspaceExperience.tsx?raw'

describe(
  'Organization Artifact Duplicate',
  () => {
    it(
      'uses the canonical Artifact duplicate API',
      () => {
        expect(
          apiSource,
        ).toContain(
          'duplicateOrganizationArtifact',
        )

        expect(
          apiSource,
        ).toContain(
          '/duplicate',
        )

        expect(
          apiSource,
        ).toContain(
          'operationId',
        )
      },
    )

    it(
      'requires a new name and stable operation identity',
      () => {
        expect(
          dialogSource,
        ).toContain(
          'New Artifact Name',
        )

        expect(
          dialogSource,
        ).toContain(
          'crypto.randomUUID()',
        )

        expect(
          dialogSource,
        ).toContain(
          'operationId',
        )
      },
    )

    it(
      'explains the copy boundary to the operator',
      () => {
        expect(
          dialogSource,
        ).toContain(
          'Versions/files',
        )

        expect(
          dialogSource,
        ).toContain(
          'Assessment bindings',
        )

        expect(
          dialogSource,
        ).toContain(
          'Automation bindings',
        )
      },
    )

    it(
      'exposes Duplicate from the canonical Artifact detail header',
      () => {
        expect(
          detailSource,
        ).toContain(
          'ContentCopyRoundedIcon',
        )

        expect(
          detailSource,
        ).toContain(
          'duplicateOrganizationArtifact',
        )

        expect(
          detailSource,
        ).toContain(
          'Duplicate',
        )
      },
    )

    it(
      'supports inventory Duplicate without Definition plumbing',
      () => {
        expect(
          actionsSource,
        ).toContain(
          'onDuplicate',
        )

        expect(
          cardSource,
        ).toContain(
          'duplicateArtifact',
        )

        expect(
          workspaceSource,
        ).toContain(
          'handleArtifactDuplicate',
        )

        expect(
          workspaceSource,
        ).toContain(
          'duplicate=true',
        )
      },
    )

    it(
      'does not offer Duplicate from the deleted recovery projection',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'canMutateArtifacts &&',
        )

        expect(
          workspaceSource,
        ).toContain(
          '!recoveryView',
        )

        expect(
          cardSource,
        ).toContain(
          '!artifact.isDeleted',
        )
      },
    )
  },
)
