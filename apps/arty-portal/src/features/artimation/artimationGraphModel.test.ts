import { expect, it } from 'vitest'
import { addGraphAction, connectGraphNodes, parseWorkflowGraph, removeGraphNode, reorderGraphSequence, type AuthoringCapabilities, type AuthoringAction } from './artimationGraphModel'
const catalog = { maximumNodes: 10, nodes: [{ type: 'sequence', ports: [{ name: 'children', kind: 'list' }] }, { type: 'condition', ports: [{ name: 'trueNode', kind: 'single' }, { name: 'falseNode', kind: 'single' }] }, { type: 'switch', ports: [{ name: 'cases', kind: 'map' }] }] } as AuthoringCapabilities
const graph = () => parseWorkflowGraph('{"graphVersion":2,"entryNodeId":"root","nodes":[{"id":"root","type":"sequence","children":["a","b"]},{"id":"a","type":"action"},{"id":"b","type":"action"},{"id":"choice","type":"condition","trueNode":"a"}]}')
it('preserves branches and deduplicates sequence connections', () => {
  const linked = connectGraphNodes(graph(), 'choice', { name: 'falseNode', kind: 'single' }, 'b')
  expect(linked.nodes[3]).toMatchObject({ trueNode: 'a', falseNode: 'b' })
  expect(connectGraphNodes(linked, 'root', { name: 'children', kind: 'list' }, 'a').nodes[0].children).toEqual(['a', 'b'])
})
it('rejects duplicate identities, self connections and unknown endpoints', () => {
  expect(() => parseWorkflowGraph('{"graphVersion":2,"entryNodeId":"a","nodes":[{"id":"a","type":"action"},{"id":"a","type":"action"}]}')).toThrow()
  expect(() => connectGraphNodes(graph(), 'a', { name: 'targetNode', kind: 'single' }, 'a')).toThrow()
  expect(() => connectGraphNodes(graph(), 'a', { name: 'targetNode', kind: 'single' }, 'foreign')).toThrow()
})
it('reorders actual sequence semantics while retaining nodes', () => {
  const moved = reorderGraphSequence(graph(), 'root', 'b', 'a')
  expect(moved.nodes[0].children).toEqual(['b', 'a']); expect(moved.nodes).toHaveLength(4)
})
it('removes references without changing the entry or other nodes', () => {
  const removed = removeGraphNode(graph(), 'a', catalog)
  expect(removed.nodes[0].children).toEqual(['b']); expect(removed.nodes[2]).not.toHaveProperty('trueNode')
  expect(() => removeGraphNode(graph(), 'root', catalog)).toThrow()
})
it('adds pinned server actions and fails closed for disabled capabilities or capacity', () => {
  const action = { actionType: 'browser.wait', version: 1, isAuthorable: true, enabledForPublication: true } as AuthoringAction
  expect(addGraphAction(graph(), action, 'new', catalog).nodes.at(-1)).toMatchObject({ actionVersion: 1, actionType: 'browser.wait' })
  expect(() => addGraphAction(graph(), { ...action, enabledForPublication: false }, 'new', catalog)).toThrow()
  expect(() => addGraphAction(graph(), action, 'new', { ...catalog, maximumNodes: 4 })).toThrow()
})
it('applies server-owned semantic defaults without exposing runtime locators', () => {
  const action = { actionType: 'browser.screenshot', version: 4, isAuthorable: true, enabledForPublication: true,
    inputs: [{ name: 'captureMode', valueType: 'string', required: true, defaultValue: 'Visible page' }] } as AuthoringAction
  const node = addGraphAction(graph(), action, 'capture', catalog).nodes.at(-1)
  expect(node).toMatchObject({ actionVersion: 4, actionType: 'browser.screenshot', captureMode: 'Visible page' })
  expect(node).not.toHaveProperty('selector')
})
