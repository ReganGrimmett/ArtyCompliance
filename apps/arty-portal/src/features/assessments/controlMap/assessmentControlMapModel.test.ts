import {
  describe,
  expect,
  it,
} from 'vitest'

import type {
  AssessmentExecutionNode,
  AssessmentExecutionWorkspace,
} from '../../../services/api/assessmentExecution'

import {
  buildAssessmentControlMapProjection,
} from './assessmentControlMapModel'

function node(
  overrides:
    Partial<
      AssessmentExecutionNode
    >,
): AssessmentExecutionNode {
  return {
    assessmentFrameworkNodeId:
      'node',

    parentAssessmentNodeId:
      null,

    frameworkNodeId:
      'framework-node',

    logicalNodeId:
      'logical-node',

    nodeKey:
      'node',

    canonicalType:
      'Objective',

    displayType:
      'Assessment Objective',

    code:
      'NODE',

    title:
      'Node',

    sortOrder:
      0,

    isAssessable:
      true,

    isScoreBearing:
      false,

    allowNotApplicable:
      true,

    rollupFromChildren:
      false,

    inheritanceAllowed:
      true,

    determination:
      null,

    workflowState:
      'NotStarted',

    evaluationState:
      'NotStarted',

    responsibilityType:
      'Organization',

    inheritedFromOrganizationId:
      null,

    sharedResponsibilityNotes:
      null,

    scoreContribution:
      0,

    implementationStatement:
      null,

    assessmentNotes:
      null,

    determinationRationale:
      null,

    executionConcurrencyToken:
      null,

    findingCount:
      0,

    workItemCount:
      0,

    evidenceRequirementCount:
      0,

    collectedEvidenceCount:
      0,

    assessmentMethods: [],

    preparationStatuses: [],

    trendingDetermination:
      null,

    assignedAssessorUserId:
      null,

    dueDateUtc:
      null,

    updatedByUserId:
      null,

    updatedAtUtc:
      null,

    ...overrides,
  }
}

function execution(
  overrides:
    Partial<
      AssessmentExecutionWorkspace
    > = {},
): AssessmentExecutionWorkspace {
  return {
    assessmentId:
      'assessment-1',

    assessmentName:
      'FY26 CMMC Assessment',

    frameworkId:
      'framework-1',

    frameworkVersionId:
      'version-current-for-assessment',

    framework:
      'CMMC Level 2',

    level:
      'L2',

    revision:
      'Rev 2',

    assessmentType:
      'Internal',

    status:
      'In Progress',

    outcome:
      null,

    progressPercent:
      50,

    readinessPercent:
      50,

    currentScore:
      null,

    maximumScore:
      110,

    scoringComplete:
      false,

    isFinalized:
      false,

    versionNumber:
      3,

    assessmentConcurrencyToken:
      'assessment-token',

    nodes: [
      node({
        assessmentFrameworkNodeId:
          'family-ac',
        frameworkNodeId:
          'framework-family-ac',
        logicalNodeId:
          'logical-family-ac',
        nodeKey:
          'AC',
        canonicalType:
          'Family',
        displayType:
          'Domain',
        code:
          'AC',
        title:
          'Access Control',
        sortOrder:
          1,
        isAssessable:
          false,
      }),

      node({
        assessmentFrameworkNodeId:
          'control-311',
        parentAssessmentNodeId:
          'family-ac',
        frameworkNodeId:
          'framework-control-311',
        logicalNodeId:
          'logical-control-311',
        nodeKey:
          'AC.L2-3.1.1',
        canonicalType:
          'Requirement',
        displayType:
          'Control',
        code:
          'AC.L2-3.1.1',
        title:
          'Authorized Access Control',
        sortOrder:
          1,
        isAssessable:
          false,
        rollupFromChildren:
          true,
      }),

      node({
        assessmentFrameworkNodeId:
          'objective-a',
        parentAssessmentNodeId:
          'control-311',
        frameworkNodeId:
          'framework-objective-a',
        logicalNodeId:
          'logical-objective-a',
        nodeKey:
          'AC.L2-3.1.1[a]',
        code:
          'AC.L2-3.1.1[a]',
        title:
          'Limit access to authorized users.',
        sortOrder:
          1,
        preparationStatuses: [
          'Complete',
        ],
        trendingDetermination:
          'Met',
        assessmentMethods: [
          'Examine',
        ],
        assignedAssessorUserId:
          'assessor-1',
        findingCount:
          1,
        collectedEvidenceCount:
          1,
        evidenceRequirementCount:
          1,
      }),

      node({
        assessmentFrameworkNodeId:
          'objective-b',
        parentAssessmentNodeId:
          'control-311',
        frameworkNodeId:
          'framework-objective-b',
        logicalNodeId:
          'logical-objective-b',
        nodeKey:
          'AC.L2-3.1.1[b]',
        code:
          'AC.L2-3.1.1[b]',
        title:
          'Limit access to permitted transactions.',
        sortOrder:
          2,
        preparationStatuses: [
          'NeedsDocumentation',
        ],
        trendingDetermination:
          null,
        workItemCount:
          1,
        evidenceRequirementCount:
          1,
      }),
    ],

    ...overrides,
  }
}

describe(
  'Assessment Control Map projection',
  () => {
    it(
      'is strictly bound to the current Assessment',
      () => {
        expect(
          () =>
            buildAssessmentControlMapProjection({
              organizationId:
                'org-1',
              assessmentId:
                'different-assessment',
              execution:
                execution(),
            }),
        ).toThrow(
          'does not belong to the current Assessment',
        )
      },
    )

    it(
      'requires the Framework version pinned to the current Assessment',
      () => {
        expect(
          () =>
            buildAssessmentControlMapProjection({
              organizationId:
                'org-1',
              assessmentId:
                'assessment-1',
              execution:
                execution({
                  frameworkVersionId:
                    null,
                }),
            }),
        ).toThrow(
          'Current Assessment Framework Version is required',
        )
      },
    )

    it(
      'projects only the current Assessment hierarchy',
      () => {
        const projection =
          buildAssessmentControlMapProjection({
            organizationId:
              'org-1',
            assessmentId:
              'assessment-1',
            execution:
              execution(),
          })

        expect(
          projection.scope,
        ).toMatchObject({
          assessmentId:
            'assessment-1',
          frameworkId:
            'framework-1',
          frameworkVersionId:
            'version-current-for-assessment',
          frameworkSelectionMode:
            'assessment-pinned',
        })

        expect(
          projection.metrics,
        ).toMatchObject({
          familyCount:
            1,
          controlCount:
            1,
          objectiveCount:
            2,
          completionPercent:
            50,
        })
      },
    )

    it(
      'uses canonical Requirements status and rollup semantics',
      () => {
        const projection =
          buildAssessmentControlMapProjection({
            organizationId:
              'org-1',
            assessmentId:
              'assessment-1',
            execution:
              execution(),
          })

        expect(
          projection.objectives.map(
            objective =>
              objective.status,
          ),
        ).toEqual([
          'trending-met',
          'needs-evidence',
        ])

        expect(
          projection.controls[0]
            ?.status,
        ).toBe(
          'needs-evidence',
        )
      },
    )

    it(
      'produces CMMC short identifiers without losing canonical IDs',
      () => {
        const projection =
          buildAssessmentControlMapProjection({
            organizationId:
              'org-1',
            assessmentId:
              'assessment-1',
            execution:
              execution(),
          })

        expect(
          projection.controls[0],
        ).toMatchObject({
          code:
            'AC.L2-3.1.1',
          shortCode:
            '3.1.1',
        })

        expect(
          projection.objectives.map(
            objective =>
              objective.shortCode,
          ),
        ).toEqual([
          '[a]',
          '[b]',
        ])
      },
    )

    it(
      'resolves current Objective location inside this Assessment only',
      () => {
        const projection =
          buildAssessmentControlMapProjection({
            organizationId:
              'org-1',
            assessmentId:
              'assessment-1',
            execution:
              execution(),
            currentAssessmentNodeId:
              'objective-b',
          })

        expect(
          projection.currentLocation,
        ).toEqual({
          assessmentFrameworkNodeId:
            'objective-b',
          familyAssessmentNodeId:
            'family-ac',
          controlAssessmentNodeId:
            'control-311',
          objectiveAssessmentNodeId:
            'objective-b',
        })
      },
    )

    it(
      'fails closed for a current location outside this Assessment',
      () => {
        expect(
          () =>
            buildAssessmentControlMapProjection({
              organizationId:
                'org-1',
              assessmentId:
                'assessment-1',
              execution:
                execution(),
              currentAssessmentNodeId:
                'other-assessment-node',
            }),
        ).toThrow(
          'outside the current Assessment',
        )
      },
    )

    it(
      'fails closed when Evidence Request data comes from another Assessment',
      () => {
        expect(
          () =>
            buildAssessmentControlMapProjection({
              organizationId:
                'org-1',
              assessmentId:
                'assessment-1',
              execution:
                execution(),
              evidenceRequests: [
                {
                  id:
                    'request-foreign',
                  assessmentId:
                    'assessment-2',
                  requirementNodeId:
                    'control-311',
                  status:
                    'Under Review',
                },
              ],
            }),
        ).toThrow(
          'does not belong to the current Assessment',
        )
      },
    )

    it(
      'attaches canonical Evidence Request state to its current Assessment Control',
      () => {
        const projection =
          buildAssessmentControlMapProjection({
            organizationId:
              'org-1',
            assessmentId:
              'assessment-1',
            execution:
              execution(),
            evidenceRequests: [
              {
                id:
                  'request-1',
                assessmentId:
                  'assessment-1',
                requirementNodeId:
                  'control-311',
                status:
                  'Under Review',
              },
              {
                id:
                  'request-2',
                assessmentId:
                  'assessment-1',
                requirementNodeId:
                  'control-311',
                status:
                  'Evidence Submitted',
              },
            ],
          })

        expect(
          projection.controls[0]
            ?.evidenceRequestStatuses,
        ).toEqual([
          'Evidence Submitted',
          'Under Review',
        ])

        expect(
          projection.families[0]
            ?.evidenceRequestStatuses,
        ).toEqual([
          'Evidence Submitted',
          'Under Review',
        ])
      },
    )
  },
)