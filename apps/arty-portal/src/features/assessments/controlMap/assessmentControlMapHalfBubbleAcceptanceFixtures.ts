import { testExecution, testNode } from './assessmentControlMapTestFixtures'
import { buildAssessmentControlMapProjection } from './assessmentControlMapModel'

/** Synthetic acceptance data with asymmetric Domains and two-digit suffixes; not official content. */
export function halfBubbleAcceptanceExecution() {
  const execution = testExecution()
  execution.framework = 'Synthetic geometry acceptance Framework'
  execution.nodes = []
  const counts = [22, 3, 9, 9, 11, 3, 6, 9, 2, 6, 3, 4, 16, 7]
  let controlIndex = 0
  counts.forEach((count, familyIndex) => {
    const familyId = `acceptance-family-${familyIndex}`
    execution.nodes.push(testNode({ assessmentFrameworkNodeId: familyId, canonicalType: 'Family', displayType: 'Domain',
      code: `D${familyIndex + 1}`, title: `Geometry Domain ${familyIndex + 1}`, sortOrder: familyIndex, isAssessable: false }))
    for (let index = 0; index < count; index++) {
      const id = `acceptance-control-${controlIndex}`
      const code = `3.${familyIndex + 1}.${index + 1}`
      execution.nodes.push(testNode({ assessmentFrameworkNodeId: id, parentAssessmentNodeId: familyId,
        canonicalType: 'Requirement', displayType: 'Control', code, title: `Geometry Control ${code}`,
        sortOrder: count - index, isAssessable: false, rollupFromChildren: true }))
      execution.nodes.push(testNode({ assessmentFrameworkNodeId: `${id}-objective-a`, parentAssessmentNodeId: id,
        code: `${code}[a]`, title: `Geometry Objective ${code}`, sortOrder: 0 }))
      controlIndex++
    }
  })
  execution.nodes = execution.nodes.map(node => ({ ...node, frameworkNodeId: `framework:${node.assessmentFrameworkNodeId}`,
    logicalNodeId: `logical:${node.assessmentFrameworkNodeId}`, nodeKey: node.code }))
  return execution
}
export function halfBubbleAcceptanceProjection() {
  return buildAssessmentControlMapProjection({ organizationId: 'org-1', assessmentId: 'assessment-1', execution: halfBubbleAcceptanceExecution() })
}
