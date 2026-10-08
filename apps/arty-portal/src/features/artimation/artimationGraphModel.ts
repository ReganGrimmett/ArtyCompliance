export type GraphNode = { id: string; type: string; [field: string]: unknown }
export type WorkflowGraph = { graphVersion: number; entryNodeId: string; nodes: GraphNode[]; variables?: unknown[]; outputs?: unknown[]; [field: string]: unknown }
export type GraphPort = { name: string; kind: 'single' | 'list' | 'map' }
export type ActionInput = { name: string; valueType: string; required: boolean; maximumLength: number | null; minimumInteger: number | null; maximumInteger: number | null
  displayLabel?: string | null; helpText?: string | null; options?: string[] | null; defaultValue?: string | null }
export type AuthoringAction = { actionType: string; version: number; label: string; category: string; requiredPermission: string | null
  supportedRunnerTypes: string[]; serviceTypePrefixes: string[]; riskClassification: string; isAuthorable: boolean
  enabledForPublication: boolean; availabilityReason: string | null; maximumTimeoutSeconds: number; inputs: ActionInput[]; outputs: { name: string; valueType: string; required: boolean }[]
  isPrimaryAuthoring?: boolean }
export type AuthoringCapabilities = { schemaVersion: number; maximumNodes: number; runnerTypes: string[]; valueTypes: string[]; failureBehaviors: string[]
  nodes: { type: string; ports: GraphPort[]; inputs?: ActionInput[] }[]; actions: AuthoringAction[] }
export function parseWorkflowGraph(text: string): WorkflowGraph {
  const value: unknown = JSON.parse(text)
  if (!value || typeof value !== 'object' || Array.isArray(value)) throw new Error('A graph object is required.')
  const graph = value as WorkflowGraph
  if (graph.graphVersion !== 2 || typeof graph.entryNodeId !== 'string' || !Array.isArray(graph.nodes) ||
    graph.nodes.some(node => !node || typeof node !== 'object' || typeof node.id !== 'string' || typeof node.type !== 'string') ||
    new Set(graph.nodes.map(node => node.id)).size !== graph.nodes.length) throw new Error('A unique typed graph is required.')
  return graph
}
export function connectGraphNodes(graph: WorkflowGraph, from: string, port: GraphPort, to: string, mapKey = ''): WorkflowGraph {
  if (from === to || !graph.nodes.some(node => node.id === from) || !graph.nodes.some(node => node.id === to)) throw new Error('Choose two distinct existing nodes.')
  if (port.kind === 'map' && !mapKey.trim()) throw new Error('A switch case key is required.')
  return { ...graph, nodes: graph.nodes.map(node => node.id !== from ? node : { ...node,
    [port.name]: port.kind === 'single' ? to : port.kind === 'list'
      ? [...new Set([...(Array.isArray(node[port.name]) ? node[port.name] as string[] : []), to])]
      : { ...(typeof node[port.name] === 'object' && !Array.isArray(node[port.name]) ? node[port.name] as object : {}), [mapKey.trim()]: to } }) }
}
export function removeGraphNode(graph: WorkflowGraph, id: string, capabilities: AuthoringCapabilities): WorkflowGraph {
  if (graph.entryNodeId === id) throw new Error('Select a different entry node before removing this node.')
  return { ...graph, nodes: graph.nodes.filter(node => node.id !== id).map(node => {
    const next = { ...node }
    for (const port of capabilities.nodes.find(item => item.type === node.type)?.ports ?? []) {
      if (port.kind === 'single' && next[port.name] === id) delete next[port.name]
      else if (port.kind === 'list' && Array.isArray(next[port.name])) next[port.name] = (next[port.name] as string[]).filter(value => value !== id)
      else if (port.kind === 'map' && next[port.name] && typeof next[port.name] === 'object') next[port.name] = Object.fromEntries(Object.entries(next[port.name] as object).filter(([, value]) => value !== id))
    }
    return next
  }) }
}
export function reorderGraphSequence(graph: WorkflowGraph, sequence: string, moved: string, before: string): WorkflowGraph {
  return { ...graph, nodes: graph.nodes.map(node => {
    if (node.id !== sequence || node.type !== 'sequence' || !Array.isArray(node.children)) return node
    const children = node.children as string[]
    if (!children.includes(moved) || !children.includes(before) || moved === before) return node
    const next = children.filter(id => id !== moved); next.splice(next.indexOf(before), 0, moved)
    return { ...node, children: next }
  }) }
}
export function addGraphAction(graph: WorkflowGraph, action: AuthoringAction, id: string, capabilities: AuthoringCapabilities, beforeId?: string) {
  if (graph.nodes.length >= capabilities.maximumNodes || graph.nodes.some(node => node.id === id)) throw new Error('The graph node limit or identity conflicts.')
  if (!action.isAuthorable || !action.enabledForPublication) throw new Error('This action is unavailable for authoring.')
  const node: GraphNode = { id, type: 'action', actionType: action.actionType, actionVersion: action.version }
  for (const input of action.inputs ?? []) {
    if (input.defaultValue === null || input.defaultValue === undefined) continue
    node[input.name] = input.valueType === 'boolean' ? input.defaultValue === 'true'
      : input.valueType === 'integer' ? Number(input.defaultValue) : input.defaultValue
  }
  const root = graph.nodes.find(item => item.id === graph.entryNodeId)
  return { ...graph, nodes: [...graph.nodes.map(item => {
    if (item !== root || item.type !== 'sequence') return item
    const children = [...(Array.isArray(item.children) ? item.children as string[] : [])]
    const index = beforeId ? children.indexOf(beforeId) : -1
    if (index >= 0) children.splice(index, 0, id); else children.push(id)
    return { ...item, children }
  }), node] }
}
