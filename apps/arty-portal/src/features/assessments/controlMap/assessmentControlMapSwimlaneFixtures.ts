import { testExecution, testNode } from './assessmentControlMapTestFixtures'

/** Test-only synthetic hierarchy. Never used as a product Framework definition. */
export function manySwimlaneFamilies(count = 120) {
  if (!Number.isSafeInteger(count) || count < 0 || count > 10000) throw new Error('Invalid synthetic Family count.')
  const execution = testExecution()
  execution.framework = 'Synthetic Swimlane Framework'
  execution.nodes = []
  for (let i = 0; i < count; i++) {
    const family = `swim-family-${i}`
    const control = `swim-control-${i}`
    const objective = `swim-objective-${i}`
    execution.nodes.push(testNode({
      assessmentFrameworkNodeId: family, code: `F${i + 1}`, title: `Synthetic Family ${i + 1}`,
      canonicalType: 'Family', displayType: 'Domain', sortOrder: i, isAssessable: false,
    }), testNode({
      assessmentFrameworkNodeId: control, parentAssessmentNodeId: family, code: `S.${i + 1}.1`,
      title: `Synthetic Control ${i + 1}`, canonicalType: 'Requirement', displayType: 'Control',
      sortOrder: 0, isAssessable: false, rollupFromChildren: true,
    }), testNode({
      assessmentFrameworkNodeId: objective, parentAssessmentNodeId: control, code: `S.${i + 1}.1[a]`,
      title: `Synthetic Objective ${i + 1}`, sortOrder: 0,
    }))
  }
  execution.nodes = execution.nodes.map(node => ({ ...node,
    frameworkNodeId: `framework:${node.assessmentFrameworkNodeId}`,
    logicalNodeId: `logical:${node.assessmentFrameworkNodeId}`, nodeKey: node.code,
  }))
  return execution
}
