import {
  describe,
  expect,
  it,
} from 'vitest'

import apiSource from '../../../../services/api/organizationArtifacts.ts?raw'
import pageSource from './ArtifactDetailWorkspacePage.tsx?raw'
import workspaceSource from './ArtifactControlMappingsShell.tsx?raw'
import modelSource from '../../models/artifactControlMappingsModel.ts?raw'

describe(
  'Organization Artifact Control Mappings management',
  () => {
    it(
      'uses dedicated canonical mutation API routes',
      () => {
        for (
          const marker
          of [
            'addOrganizationArtifactObjectiveMappings',
            'updateOrganizationArtifactObjectiveMappingRationale',
            'removeOrganizationArtifactObjectiveMapping',
            '/objective-mappings',
            '/rationale',
            '/remove',
            'expectedConcurrencyToken',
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
      'projects mapping creation and last-updated timestamps',
      () => {
        expect(
          apiSource,
        ).toContain(
          'createdAtUtc: string',
        )

        expect(
          apiSource,
        ).toContain(
          'updatedAtUtc: string | null',
        )

        expect(
          workspaceSource,
        ).toContain(
          'mapping.updatedAtUtc ??',
        )

        expect(
          workspaceSource,
        ).toContain(
          'mapping.createdAtUtc',
        )
      },
    )

    it(
      'provides summary counts, search, and Family filtering',
      () => {
        for (
          const marker
          of [
            'Mapping Summary',
            'Total mapped Objectives',
            'Search mappings',
            'All Families',
            'buildArtifactControlMappingFamilySummaries',
            'filterArtifactControlMappings',
          ]
        ) {
          expect(
            workspaceSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'adds mappings through the exact Framework Version and existing Objective selector model',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'props.artifact.frameworkVersionId',
        )

        expect(
          workspaceSource,
        ).toContain(
          'getFrameworkVersion',
        )

        expect(
          workspaceSource,
        ).toContain(
          'flattenFrameworkObjectives',
        )

        expect(
          workspaceSource,
        ).toContain(
          'ArtifactObjectiveMultiSelect',
        )

        expect(
          workspaceSource,
        ).toContain(
          'mappingRationale',
        )
      },
    )

    it(
      'supports in-page rationale editing and confirmed removal',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'updateOrganizationArtifactObjectiveMappingRationale',
        )

        expect(
          workspaceSource,
        ).toContain(
          'Mapping Rationale',
        )

        expect(
          workspaceSource,
        ).toContain(
          'Remove Mapping',
        )

        expect(
          workspaceSource,
        ).toContain(
          'removeOrganizationArtifactObjectiveMapping',
        )

        expect(
          workspaceSource,
        ).toContain(
          'will be recorded in Artifact history',
        )
      },
    )

    it(
      'renders the required mapping table columns',
      () => {
        for (
          const column
          of [
            'Objective',
            'Control Name',
            'Family',
            'Rationale',
            'Last Updated',
            'Actions',
          ]
        ) {
          expect(
            workspaceSource,
          ).toContain(
            column,
          )
        }
      },
    )

    it(
      'exports only the current filtered set to Excel',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'downloadArtifactControlMappingsExcel',
        )

        expect(
          workspaceSource,
        ).toContain(
          'filteredMappings',
        )

        expect(
          workspaceSource,
        ).toContain(
          'Export Excel',
        )

        expect(
          modelSource,
        ).toContain(
          'application/vnd.ms-excel',
        )

        for (
          const header
          of [
            "'Name'",
            "'Objective Mappings'",
            "'Rationale'",
          ]
        ) {
          expect(
            modelSource,
          ).toContain(
            header,
          )
        }
      },
    )

    it(
      'passes Artifact concurrency, permission, and refresh state from the canonical detail page',
      () => {
        expect(
          pageSource,
        ).toContain(
          'artifact={',
        )

        expect(
          pageSource,
        ).toContain(
          'canManage={',
        )

        expect(
          pageSource,
        ).toContain(
          'canMutateArtifact',
        )

        expect(
          pageSource,
        ).toContain(
          'onSaved={',
        )

        expect(
          pageSource,
        ).toContain(
          'refresh',
        )

        expect(
          workspaceSource,
        ).toContain(
          'props.artifact.concurrencyToken',
        )
      },
    )

    it(
      'keeps mapping mutations disabled for archived and deleted Artifacts',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          '!props.artifact.isArchived',
        )

        expect(
          workspaceSource,
        ).toContain(
          '!props.artifact.isDeleted',
        )
      },
    )
  },
)
