import {
  describe,
  expect,
  it,
} from 'vitest'

import type {
  AssessmentExecutionNode,
} from '../../../../services/api/assessmentExecution'

import {
  buildAssessmentRequirementHierarchy,
  filterAndSortAssessmentRequirementItems,
  getAssessmentRequirementRollup,
  normalizeAssessmentRequirementSelection,
  resolveAssessmentRequirementLevel,
  resolveRequirementNodeKind,
  resolveRequirementStatus,
} from './assessmentRequirementsExperienceModel'


function node(
  overrides:
    Partial<AssessmentExecutionNode> &
    Pick<
      AssessmentExecutionNode,
      'assessmentFrameworkNodeId' |
      'nodeKey' |
      'canonicalType' |
      'displayType' |
      'code' |
      'title'
    >,
): AssessmentExecutionNode {
  return {
    parentAssessmentNodeId:
      null,
    frameworkNodeId:
      overrides
        .assessmentFrameworkNodeId,
    logicalNodeId:
      overrides.nodeKey,
    sortOrder:
      0,
    isScoreBearing:
      false,
    isAssessable:
      false,
    scoreContribution:
      0,
    allowNotApplicable:
      false,
    rollupFromChildren:
      false,
    inheritanceAllowed:
      false,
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
    ...overrides,
  }
}


const nodes:
AssessmentExecutionNode[] = [
  node({
    assessmentFrameworkNodeId:
      'domain-ac',
    nodeKey:
      'domain-ac',
    canonicalType:
      'Domain',
    displayType:
      'Domain',
    code:
      'AC',
    title:
      'Access Control',
    sortOrder:
      1,
  }),

  node({
    assessmentFrameworkNodeId:
      'domain-au',
    nodeKey:
      'domain-au',
    canonicalType:
      'Domain',
    displayType:
      'Domain',
    code:
      'AU',
    title:
      'Audit and Accountability',
    sortOrder:
      2,
  }),

  node({
    assessmentFrameworkNodeId:
      'control-ac-1',
    parentAssessmentNodeId:
      'domain-ac',
    nodeKey:
      'control-ac-1',
    canonicalType:
      'Control',
    displayType:
      'Requirement',
    code:
      'AC.L2-3.1.1',
    title:
      'Authorized Access Control',
    sortOrder:
      1,
  }),

  node({
    assessmentFrameworkNodeId:
      'objective-a',
    parentAssessmentNodeId:
      'control-ac-1',
    nodeKey:
      'objective-a',
    canonicalType:
      'Objective',
    displayType:
      'Assessment Objective',
    code:
      '[a]',
    title:
      'Identify authorized users',
    evaluationState:
      'TrendingMet',
    collectedEvidenceCount:
      2,
    evidenceRequirementCount:
      2,
    sortOrder:
      1,
  }),

  node({
    assessmentFrameworkNodeId:
      'objective-b',
    parentAssessmentNodeId:
      'control-ac-1',
    nodeKey:
      'objective-b',
    canonicalType:
      'Objective',
    displayType:
      'Assessment Objective',
    code:
      '[b]',
    title:
      'Authenticate system users',
    evaluationState:
      'NeedsEvidence',
    evidenceRequirementCount:
      1,
    sortOrder:
      2,
  }),
]


describe(
  'assessment Requirements hierarchy',
  () => {
    it(
      'classifies configured hierarchy node types',
      () => {
        expect(
          resolveRequirementNodeKind(
            nodes[0],
          ),
        ).toBe(
          'domain',
        )

        expect(
          resolveRequirementNodeKind(
            nodes[2],
          ),
        ).toBe(
          'control',
        )

        expect(
          resolveRequirementNodeKind(
            nodes[3],
          ),
        ).toBe(
          'objective',
        )
      },
    )

    it(
      'builds Domain to Control to Objective relationships',
      () => {
        const hierarchy =
          buildAssessmentRequirementHierarchy(
            nodes,
          )

        expect(
          hierarchy.domains,
        ).toHaveLength(
          2,
        )

        expect(
          hierarchy
            .controlsByDomainId
            .get(
              'domain-ac',
            ),
        ).toHaveLength(
          1,
        )

        expect(
          hierarchy
            .objectivesByControlId
            .get(
              'control-ac-1',
            ),
        ).toHaveLength(
          2,
        )
      },
    )

    it(
      'calculates objective rollups from real execution state',
      () => {
        const hierarchy =
          buildAssessmentRequirementHierarchy(
            nodes,
          )

        const accessControl =
          hierarchy
            .nodeById
            .get(
              'domain-ac',
            )!

        const rollup =
          getAssessmentRequirementRollup(
            hierarchy,
            accessControl,
          )

        expect(
          rollup.controlCount,
        ).toBe(
          1,
        )

        expect(
          rollup.objectiveCount,
        ).toBe(
          2,
        )

        expect(
          rollup.statuses
            .trendingMet,
        ).toBe(
          1,
        )

        expect(
          rollup.statuses
            .needsEvidence,
        ).toBe(
          1,
        )
      },
    )

    it(
      'resolves execution statuses without inventing assessment data',
      () => {
        expect(
          resolveRequirementStatus(
            nodes[3],
          ),
        ).toBe(
          'trending-met',
        )

        expect(
          resolveRequirementStatus(
            nodes[4],
          ),
        ).toBe(
          'needs-evidence',
        )
      },
    )

    it(
      'filters hierarchy items by search and status',
      () => {
        const hierarchy =
          buildAssessmentRequirementHierarchy(
            nodes,
          )

        const results =
          filterAndSortAssessmentRequirementItems(
            hierarchy,
            hierarchy.domains,
            {
              search:
                'Access',
              status:
                'needs-evidence',
              sort:
                'framework',
            },
          )

        expect(
          results.map(
            item =>
              item.node.code,
          ),
        ).toEqual([
          'AC',
        ])
      },
    )

    it(
      'normalizes deep links back to their Domain and Control context',
      () => {
        const hierarchy =
          buildAssessmentRequirementHierarchy(
            nodes,
          )

        expect(
          normalizeAssessmentRequirementSelection(
            hierarchy,
            {
              domainId:
                null,
              controlId:
                null,
              objectiveId:
                'objective-a',
            },
          ),
        ).toEqual({
          domainId:
            'domain-ac',
          controlId:
            'control-ac-1',
          objectiveId:
            'objective-a',
        })
      },
    )

    it(
      'resolves one focused main-content level at a time',
      () => {
        expect(
          resolveAssessmentRequirementLevel({
            domainId:
              null,
            controlId:
              null,
            objectiveId:
              null,
          }),
        ).toBe(
          'domains',
        )

        expect(
          resolveAssessmentRequirementLevel({
            domainId:
              'domain-ac',
            controlId:
              null,
            objectiveId:
              null,
          }),
        ).toBe(
          'controls',
        )

        expect(
          resolveAssessmentRequirementLevel({
            domainId:
              'domain-ac',
            controlId:
              'control-ac-1',
            objectiveId:
              null,
          }),
        ).toBe(
          'objectives',
        )

        expect(
          resolveAssessmentRequirementLevel({
            domainId:
              'domain-ac',
            controlId:
              'control-ac-1',
            objectiveId:
              'objective-a',
          }),
        ).toBe(
          'objective',
        )
      },
    )
  },
)