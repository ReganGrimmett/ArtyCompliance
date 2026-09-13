import { testExecution, testNode } from './assessmentControlMapTestFixtures'
import { buildAssessmentControlMapProjection } from './assessmentControlMapModel'

/** Synthetic scale/legibility fixture, not an authoritative compliance Framework. */
export function largeControlMapExecution() {
  const execution = testExecution()
  execution.framework = 'Synthetic scale Framework'
  execution.nodes = []
  let controlIndex = 0
  const familyCounts = [22, ...Array<number>(10).fill(7), ...Array<number>(3).fill(6)]
  familyCounts.forEach((count, familyIndex) => {
    const familyId = `large-family-${familyIndex}`
    execution.nodes.push(testNode({
      assessmentFrameworkNodeId: familyId, code: `D${familyIndex + 1}`,
      title: `Synthetic Domain ${familyIndex + 1}`, canonicalType: 'Family',
      displayType: 'Domain', sortOrder: familyIndex, isAssessable: false,
    }))
    for (let index = 0; index < count; index++) {
      const controlId = `large-control-${controlIndex}`
      const code = `3.${familyIndex + 1}.${index + 1}`
      execution.nodes.push(testNode({
        assessmentFrameworkNodeId: controlId, parentAssessmentNodeId: familyId, code,
        title: `Synthetic Control ${controlIndex + 1}`, canonicalType: 'Requirement',
        displayType: 'Control', sortOrder: index, isAssessable: false, rollupFromChildren: true,
      }))
      const countObjectives = controlIndex < 10 ? 2 : 3
      for (let objectiveIndex = 0; objectiveIndex < countObjectives; objectiveIndex++) {
        const objectiveId = `${controlId}-objective-${objectiveIndex}`
        execution.nodes.push(testNode({
          assessmentFrameworkNodeId: objectiveId, parentAssessmentNodeId: controlId,
          code: `${code}[${String.fromCharCode(97 + objectiveIndex)}]`,
          title: `Synthetic Objective ${objectiveIndex + 1}`, sortOrder: objectiveIndex,
        }))
      }
      controlIndex++
    }
  })
  execution.nodes = execution.nodes.map(node => ({
    ...node, frameworkNodeId: `framework:${node.assessmentFrameworkNodeId}`,
    logicalNodeId: `logical:${node.assessmentFrameworkNodeId}`, nodeKey: node.code,
  }))
  return execution
}
export function largeControlMapProjection() {
  return buildAssessmentControlMapProjection({
    organizationId: 'org-1', assessmentId: 'assessment-1', execution: largeControlMapExecution(),
  })
}
