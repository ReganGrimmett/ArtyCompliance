import {
  describe,
  expect,
  it,
} from 'vitest'

import type {
  OrganizationArtifactAssessmentUse,
} from '../../../services/api/organizationArtifacts'

import {
  artifactAssessmentUsageAll,
  artifactAssessmentUsageExportHeaders,
  buildArtifactAssessmentUsageExcelXml,
  buildArtifactAssessmentUsageExportRows,
  buildArtifactAssessmentUsageSummary,
  filterArtifactAssessmentUses,
} from './artifactAssessmentUsageModel'

function usage(
  overrides:
    Partial<OrganizationArtifactAssessmentUse> = {},
): OrganizationArtifactAssessmentUse {
  return {
    associationId:
      'association-1',
    assessmentId:
      'assessment-1',
    artifactVersionId:
      'version-1',
    isActive:
      true,
    assessmentFrameworkNodeIds:
      ['node-1'],
    linkedAtUtc:
      '2026-09-01T12:00:00Z',
    assessmentName:
      'CMMC Level 2 Assessment',
    assessmentType:
      'C3PAO',
    assessmentStatus:
      'In Progress',
    artifactDueDate:
      '2026-10-01T00:00:00Z',
    lastActivityAtUtc:
      '2026-09-05T12:00:00Z',
    primaryResources: [
      {
        assignmentId:
          'assignment-1',
        roleKey:
          'lead-assessor',
        roleName:
          'Lead Assessor',
        assignedUserId:
          'user-1',
        displayName:
          'Alex Example',
      },
    ],
    submissionStatus:
      'Under Review',
    evidenceRequestCount:
      2,
    ...overrides,
  }
}

describe(
  'Artifact Assessments Using model',
  () => {
    it(
      'summarizes active relationships only',
      () => {
        const result =
          buildArtifactAssessmentUsageSummary(
            [
              usage(),
              usage({
                associationId:
                  'association-2',
                assessmentId:
                  'assessment-2',
                isActive:
                  false,
              }),
            ],
          )

        expect(
          result.total,
        ).toBe(
          1,
        )

        expect(
          result.byType,
        ).toEqual({
          C3PAO:
            1,
        })

        expect(
          result.byStatus,
        ).toEqual({
          'In Progress':
            1,
        })

        expect(
          result.bySubmissionStatus,
        ).toEqual({
          'Under Review':
            1,
        })
      },
    )

    it(
      'filters by search, type, lifecycle status, and submission status',
      () => {
        const result =
          filterArtifactAssessmentUses(
            [
              usage(),
              usage({
                associationId:
                  'association-2',
                assessmentId:
                  'assessment-2',
                assessmentName:
                  'Readiness Review',
                assessmentType:
                  'Readiness',
                assessmentStatus:
                  'Preparation',
                submissionStatus:
                  'Open',
              }),
            ],
            {
              search:
                'Alex',
              assessmentType:
                'C3PAO',
              assessmentStatus:
                'In Progress',
              submissionStatus:
                'Under Review',
            },
          )

        expect(
          result,
        ).toHaveLength(
          1,
        )

        expect(
          result[0]
            .assessmentName,
        ).toBe(
          'CMMC Level 2 Assessment',
        )
      },
    )

    it(
      'supports the unfiltered sentinel',
      () => {
        const result =
          filterArtifactAssessmentUses(
            [
              usage(),
            ],
            {
              search:
                '',
              assessmentType:
                artifactAssessmentUsageAll,
              assessmentStatus:
                artifactAssessmentUsageAll,
              submissionStatus:
                artifactAssessmentUsageAll,
            },
          )

        expect(
          result,
        ).toHaveLength(
          1,
        )
      },
    )

    it(
      'exports the exact business columns',
      () => {
        expect(
          artifactAssessmentUsageExportHeaders,
        ).toEqual([
          'Assessment Name',
          'Type',
          'Status',
          'Primary Resources',
          'Artifact Due Date',
          'Submission Status',
          'Last Activity',
        ])

        const rows =
          buildArtifactAssessmentUsageExportRows(
            [
              usage(),
            ],
          )

        expect(
          rows[0],
        ).toContain(
          'Alex Example (Lead Assessor)',
        )

        expect(
          rows[0],
        ).toContain(
          'Under Review',
        )
      },
    )

    it(
      'escapes SpreadsheetML values safely',
      () => {
        const xml =
          buildArtifactAssessmentUsageExcelXml(
            [
              usage({
                assessmentName:
                  'A & B <Review>',
              }),
            ],
          )

        expect(
          xml,
        ).toContain(
          'A &amp; B &lt;Review&gt;',
        )

        expect(
          xml,
        ).toContain(
          'xmlns:ss="urn:schemas-microsoft-com:office:spreadsheet"',
        )
      },
    )
  },
)