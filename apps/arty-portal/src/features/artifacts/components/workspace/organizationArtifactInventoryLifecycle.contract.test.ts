import {
  describe,
  expect,
  it,
} from 'vitest'

import routerSource from '../../../../app/router.tsx?raw'
import actionsSource from './ArtifactInventoryActions.tsx?raw'
import cardSource from './ArtifactInventoryCard.tsx?raw'
import editPageSource from './ArtifactEditPage.tsx?raw'
import gridSource from './ArtifactInventoryCardGrid.tsx?raw'
import inventorySource from './ArtifactDefinitionInventory.tsx?raw'
import tableSource from './ArtifactInventoryTable.tsx?raw'
import toolbarSource from './ArtifactInventoryToolbar.tsx?raw'
import workspaceSource from './ArtifactWorkspaceExperience.tsx?raw'

describe(
  'Organization Artifact inventory lifecycle',
  () => {
    it(
      'uses canonical Artifact inventory callbacks instead of Definition lifecycle callbacks',
      () => {
        for (
          const source
          of [
            tableSource,
            gridSource,
            inventorySource,
          ]
        ) {
          expect(
            source,
          ).toContain(
            'ArtifactInventoryItem',
          )

          expect(
            source,
          ).not.toContain(
            'ArtifactDefinitionRegistryState',
          )
        }
      },
    )

    it(
      'renders canonical lifecycle action names',
      () => {
        for (
          const label
          of [
            'Open',
            'Edit',
            'Duplicate',
            'Archive',
            'Restore',
            'Delete',
            'Restore Deleted',
          ]
        ) {
          expect(
            actionsSource,
          ).toContain(
            label,
          )
        }

        expect(
          actionsSource,
        ).not.toContain(
          'Remove',
        )
      },
    )

    it(
      'hides unavailable lifecycle actions instead of disabling unauthorized actions',
      () => {
        expect(
          actionsSource,
        ).toContain(
          '{props.onDelete &&',
        )

        expect(
          actionsSource,
        ).toContain(
          '{props.onRestoreDeleted &&',
        )

        expect(
          actionsSource,
        ).not.toContain(
          'disabled={!props.onDelete',
        )
      },
    )

    it(
      'separates active archived and deleted Artifact behavior',
      () => {
        expect(
          tableSource,
        ).toContain(
          '!artifact.isArchived',
        )

        expect(
          tableSource,
        ).toContain(
          '!artifact.isDeleted',
        )

        expect(
          tableSource,
        ).toContain(
          'artifact?.isArchived',
        )

        expect(
          tableSource,
        ).toContain(
          'artifact?.isDeleted',
        )
      },
    )

    it(
      'uses permission claims rather than role-string inference',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'artyPermissions.artifactUpload',
        )

        expect(
          workspaceSource,
        ).toContain(
          'artyPermissions.artifactGovernanceManage',
        )

        expect(
          workspaceSource,
        ).not.toContain(
          'role ===',
        )
      },
    )

    it(
      'keeps deleted recovery as a filtered view of the Artifact inventory',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'Deleted Recovery',
        )

        expect(
          workspaceSource,
        ).toContain(
          'deletedOnly:',
        )

        expect(
          workspaceSource,
        ).toContain(
          'includeDeleted:',
        )

        expect(
          workspaceSource,
        ).not.toContain(
          '/artifacts/deleted',
        )
      },
    )

    it(
      'restricts tombstones to governance recovery actions',
      () => {
        expect(
          tableSource,
        ).toContain(
          'onRestoreDeleted',
        )

        expect(
          cardSource,
        ).toContain(
          'restoreDeletedArtifact',
        )

        expect(
          workspaceSource,
        ).toContain(
          'restore-deleted',
        )
      },
    )

    it(
      'disables Show Archived while the tombstone recovery projection is active',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          'showArchivedDisabled',
        )

        expect(
          workspaceSource,
        ).toContain(
          'showArchivedDisabled={',
        )

        expect(
          workspaceSource,
        ).toContain(
          'recoveryView',
        )
      },
    )

    it(
      'routes inventory Edit to the dedicated canonical Artifact edit page',
      () => {
        expect(
          workspaceSource,
        ).toMatch(
          /\/artifacts\/\$\{artifact\.artifactId\}\/edit/,
        )

        expect(
          workspaceSource,
        ).not.toContain(
          '&edit=true',
        )

        expect(
          routerSource,
        ).toMatch(
          /path:\s*['"]artifacts\/:artifactId\/edit['"][\s\S]*?artyPermissions\.artifactUpload[\s\S]*?<ArtifactEditPage\s*\/>/,
        )

        expect(
          editPageSource,
        ).toContain(
          'OrganizationArtifactEditForm',
        )
      },
    )
  },
)
