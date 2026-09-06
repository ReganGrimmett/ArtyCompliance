import {
  describe,
  expect,
  it,
} from 'vitest'

import apiSource from '../../../../services/api/organizationArtifacts.ts?raw'
import pageSource from './ArtifactDetailWorkspacePage.tsx?raw'
import workspaceSource from './ArtifactAssessmentsUsingWorkspace.tsx?raw'
import modelSource from '../../models/artifactAssessmentUsageModel.ts?raw'

describe(
  'Organization Artifact Assessments Using workspace',
  () => {
    it(
      'extends the canonical API projection with derived usage metadata',
      () => {
        for (
          const marker
          of [
            'primaryResources',
            'submissionStatus',
            'evidenceRequestCount',
            'displayName',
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
      'renders the required Assessment usage table columns',
      () => {
        for (
          const column
          of [
            'Assessment Name',
            'Type',
            'Status',
            'Primary Resources',
            'Artifact Due Date',
            'Submission Status',
            'Last Activity',
            'Action',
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
      'provides search and canonical derived filters',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'Search Assessments',
        )

        expect(
          workspaceSource,
        ).toContain(
          'All Types',
        )

        expect(
          workspaceSource,
        ).toContain(
          'All Statuses',
        )

        expect(
          workspaceSource,
        ).toContain(
          'All Submission States',
        )
      },
    )

    it(
      'shows primary resource names and roles without exposing identifiers',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'resource.displayName',
        )

        expect(
          workspaceSource,
        ).toContain(
          'resource.roleName',
        )

        expect(
          workspaceSource,
        ).not.toContain(
          'resource.assignedUserId}'
        )
      },
    )

    it(
      'keeps Assessment relationship management read-only from Artifact workspace',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'managed from the Assessment workspace',
        )

        expect(
          workspaceSource,
        ).not.toContain(
          'Add Assessment',
        )

        expect(
          workspaceSource,
        ).not.toContain(
          'Remove Assessment',
        )

        expect(
          workspaceSource,
        ).not.toContain(
          'Unlink Assessment',
        )
      },
    )

    it(
      'exposes only Go to Assessment as the row action',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'Go to Assessment',
        )

        expect(
          workspaceSource,
        ).toContain(
          '/assessments/${encodeURIComponent(',
        )
      },
    )

    it(
      'exports all filtered rows using the exact business headers',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'filteredUses',
        )

        expect(
          workspaceSource,
        ).toContain(
          'downloadArtifactAssessmentUsageExcel',
        )

        for (
          const header
          of [
            'Assessment Name',
            'Type',
            'Status',
            'Primary Resources',
            'Artifact Due Date',
            'Submission Status',
            'Last Activity',
          ]
        ) {
          expect(
            modelSource,
          ).toContain(
            `'${header}'`,
          )
        }
      },
    )

    it(
      'replaces the old GUID-only tab surface with the dedicated workspace',
      () => {
        expect(
          pageSource,
        ).toContain(
          'ArtifactAssessmentsUsingWorkspace',
        )

        expect(
          pageSource,
        ).not.toContain(
          'Assessment {usage.assessmentId}',
        )
      },
    )
  },
)