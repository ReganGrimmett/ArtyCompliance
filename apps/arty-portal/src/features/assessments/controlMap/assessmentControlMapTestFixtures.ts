import type {
  AssessmentExecutionNode, AssessmentExecutionWorkspace,
} from '../../../services/api/assessmentExecution'
import { buildAssessmentControlMapProjection } from './assessmentControlMapModel'

export function testNode(overrides: Partial<AssessmentExecutionNode>): AssessmentExecutionNode {
  return {
    assessmentFrameworkNodeId: 'node', parentAssessmentNodeId: null, frameworkNodeId: 'framework-node',
    logicalNodeId: 'logical-node', nodeKey: 'node', canonicalType: 'Objective', displayType: 'Objective',
    code: 'NODE', title: 'Node', sortOrder: 0, isAssessable: true, isScoreBearing: false,
    allowNotApplicable: true, rollupFromChildren: false, inheritanceAllowed: true, determination: null,
    workflowState: 'NotStarted', evaluationState: 'NotStarted', responsibilityType: 'Organization',
    inheritedFromOrganizationId: null, sharedResponsibilityNotes: null, scoreContribution: 0,
    implementationStatement: null, assessmentNotes: null, determinationRationale: null,
    executionConcurrencyToken: null, findingCount: 0, workItemCount: 0, evidenceRequirementCount: 0,
    collectedEvidenceCount: 0, assessmentMethods: [], preparationStatuses: [], trendingDetermination: null,
    assignedAssessorUserId: null, dueDateUtc: null, updatedByUserId: null, updatedAtUtc: null, ...overrides,
  }
}
export function testExecution(): AssessmentExecutionWorkspace {
  return {
    assessmentId: 'assessment-1', assessmentName: 'Assessment', frameworkId: 'framework-1',
    frameworkVersionId: 'pinned-version-1', framework: 'Test Framework', level: 'L2', revision: 'Rev 2',
    assessmentType: 'Internal', status: 'In Progress', outcome: null, progressPercent: 50,
    readinessPercent: 50, currentScore: null, maximumScore: 110, scoringComplete: false,
    isFinalized: false, versionNumber: 3, assessmentConcurrencyToken: 'token',
    nodes: [
      testNode({ assessmentFrameworkNodeId: 'family-ac', canonicalType: 'Family', displayType: 'Domain',
        code: 'AC', title: 'Access Control', isAssessable: false }),
      testNode({ assessmentFrameworkNodeId: 'control-311', parentAssessmentNodeId: 'family-ac',
        canonicalType: 'Requirement', displayType: 'Control', code: 'AC.L2-3.1.1',
        title: 'Authorized system access', isAssessable: false, rollupFromChildren: true }),
      testNode({ assessmentFrameworkNodeId: 'objective-a', parentAssessmentNodeId: 'control-311',
        code: 'AC.L2-3.1.1[a]', title: 'Identify authorized users', sortOrder: 1,
        preparationStatuses: ['Complete'], trendingDetermination: 'Met', findingCount: 1,
        assessmentMethods: ['Examine'], assignedAssessorUserId: 'assessor-1', collectedEvidenceCount: 1,
        updatedAtUtc: '2026-09-12T12:00:00Z' }),
      testNode({ assessmentFrameworkNodeId: 'objective-b', parentAssessmentNodeId: 'control-311',
        code: 'AC.L2-3.1.1[b]', title: 'Limit permitted transactions', sortOrder: 2,
        preparationStatuses: ['NeedsDocumentation'], workItemCount: 1, assessmentMethods: ['Interview'] }),
      testNode({ assessmentFrameworkNodeId: 'family-au', canonicalType: 'Family', displayType: 'Domain',
        code: 'AU', title: 'Audit and Accountability', isAssessable: false, sortOrder: 1 }),
      testNode({ assessmentFrameworkNodeId: 'control-331', parentAssessmentNodeId: 'family-au',
        canonicalType: 'Requirement', displayType: 'Control', code: 'AU.L2-3.3.1',
        title: 'Audit record creation', isAssessable: false, rollupFromChildren: true }),
      testNode({ assessmentFrameworkNodeId: 'objective-c', parentAssessmentNodeId: 'control-331',
        code: 'AU.L2-3.3.1[a]', title: 'Create audit records' }),
    ],
  }
}
export function testProjection() {
  return buildAssessmentControlMapProjection({
    organizationId: 'org-1', assessmentId: 'assessment-1', execution: testExecution(),
    currentAssessmentNodeId: 'objective-a',
    evidenceRequests: [{ id: 'request-1', assessmentId: 'assessment-1',
      requirementNodeId: 'control-311', status: 'Under Review' }],
  })
}
