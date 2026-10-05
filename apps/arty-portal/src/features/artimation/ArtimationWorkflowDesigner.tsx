import ArtimationGraphConnections from './ArtimationGraphConnections'
import { useState, useRef } from 'react'
import { Alert, Box, Button, Card, CardContent, Chip, Divider, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { useArtySession } from '../../auth/ArtySessionContext'
import { apiClient } from '../../services/api/client'
import { authoringPath } from '../../services/api/artimationAuthoring'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import { addGraphAction, connectGraphNodes, parseWorkflowGraph, removeGraphNode, reorderGraphSequence,
  type AuthoringCapabilities, type ActionInput, type GraphNode, type WorkflowGraph } from './artimationGraphModel'
const paletteLoader = async (target: string, signal: AbortSignal) => (await apiClient.get<AuthoringCapabilities>(`${authoringPath(target, 'recipes')}/capabilities`, { signal })).data
export default function ArtimationWorkflowDesigner({ text, onChange, runnerType, serviceType, editable, onValidityChange }: {
  text: string; onChange: (text: string) => void; runnerType: string; serviceType: string; editable: boolean; onValidityChange?: (valid: boolean) => void
}) {
  const session = useArtySession(); const read = useArtimationRead(paletteLoader, true)
  const [selected, setSelected] = useState<string | null>(null); const [portName, setPortName] = useState('')
  const [target, setTarget] = useState(''); const [mapKey, setMapKey] = useState(''); const [error, setError] = useState<string | null>(null)
  const invalidInputs = useRef(new Set<string>())
  const [advanced, setAdvanced] = useState(''); const [advancedBase, setAdvancedBase] = useState('')
  let graph: WorkflowGraph | null = null
  try { graph = parseWorkflowGraph(text) } catch { /* Preserve invalid/legacy source for the Advanced Editor. */ }
  const chosen = graph?.nodes.find(node => node.id === selected)
  const capabilities = read.data
  const commit = (operation: () => WorkflowGraph) => {
    if (!editable) return
    try { const next = operation(); onChange(JSON.stringify(next, null, 2)); const updated = next.nodes.find(node => node.id === selected); if (updated) { setAdvanced(JSON.stringify(updated, null, 2)); setAdvancedBase(JSON.stringify(updated)) }; setError(null) } catch (failure) { setError(failure instanceof Error ? failure.message : 'The graph edit could not be applied.') }
  }
  const choose = (node: GraphNode) => { invalidInputs.current.clear(); onValidityChange?.(true); setSelected(node.id); setAdvanced(JSON.stringify(node, null, 2)); setAdvancedBase(JSON.stringify(node)); setPortName(''); setError(null) }
  const advancedText = chosen && advancedBase !== JSON.stringify(chosen) ? JSON.stringify(chosen, null, 2) : advanced
  const ports = capabilities?.nodes.find(item => item.type === chosen?.type)?.ports ?? []
  const link = (destination: string) => {
    const port = ports.find(item => item.name === portName)
    if (!graph || !chosen || !port) { setError('Select the source node and a connection port.'); return }
    commit(() => connectGraphNodes(graph!, chosen.id, port, destination, mapKey))
  }
  const compatible = capabilities?.actions.filter(action => action.supportedRunnerTypes.includes(runnerType) &&
    (action.serviceTypePrefixes.length === 0 || action.serviceTypePrefixes.some(prefix => serviceType.startsWith(prefix)))) ?? []
  const applyInput = (name: string, value: unknown) => commit(() => ({ ...graph!, nodes: graph!.nodes.map(node => node.id === chosen?.id ? { ...node, [name]: value } : node) }))
  const controlInputs = capabilities?.nodes.find(item => item.type === chosen?.type)?.inputs ?? []
  const action = capabilities?.actions.find(item => item.actionType === chosen?.actionType && item.version === chosen?.actionVersion)
  const ordered = graph?.nodes.find(node => node.id === graph?.entryNodeId)?.children
  const nodes = graph ? (Array.isArray(ordered) ? [...graph.nodes].sort((left, right) => {
    const a = ordered.indexOf(left.id); const b = ordered.indexOf(right.id); return (a < 0 ? -1 : a) - (b < 0 ? -1 : b)
  }) : graph.nodes) : []
  return <Stack spacing={2}>
    <Typography variant="h6">Workflow Designer</Typography><AuthoringReadState {...read} />
    {error && <Alert severity="error">{error}</Alert>}
    {!graph && <Alert severity="info">The current source is not a typed graph. Keep editing it in the Advanced Editor or initialize a new graph explicitly.</Alert>}
    {!graph && editable && capabilities && <Button onClick={() => onChange(JSON.stringify({ graphVersion: capabilities.schemaVersion, entryNodeId: 'root', variables: [], outputs: [], nodes: [{ id: 'root', type: 'sequence', children: [] }] }, null, 2))}>Initialize typed graph</Button>}
    {graph && capabilities && <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', lg: 'minmax(200px, 0.8fr) minmax(280px, 1.4fr) minmax(280px, 1fr)' } }}>
      <Card variant="outlined"><CardContent><Stack spacing={1}><Typography variant="subtitle1">Action palette</Typography>
        {compatible.map(item => {
          const permitted = !item.requiredPermission || session.context?.permissions.includes(item.requiredPermission)
          const enabled = editable && permitted && item.isAuthorable && item.enabledForPublication
          const identity = `${item.actionType}@${item.version}`
          return <Box key={identity} draggable={enabled} onDragStart={event => event.dataTransfer.setData('application/arty-action', identity)}>
            <Button fullWidth disabled={!enabled} sx={{ justifyContent: 'flex-start', textAlign: 'left' }} onClick={() => commit(() => addGraphAction(graph!, item, `step-${crypto.randomUUID()}`, capabilities))}>{item.label}</Button>
            {!enabled && item.availabilityReason && <Typography variant="caption">{item.availabilityReason}</Typography>}
          </Box>
        })}
        <Divider /><TextField select label="Add control node" value="" disabled={!editable || graph.nodes.length >= capabilities.maximumNodes} onChange={event => {
          const descriptor = capabilities.nodes.find(item => item.type === event.target.value)
          if (!descriptor || !graph) return
          const node: GraphNode = { id: `step-${crypto.randomUUID()}`, type: descriptor.type }
          for (const port of descriptor.ports) node[port.name] = port.kind === 'list' ? [] : port.kind === 'map' ? {} : ''
          commit(() => ({ ...graph!, nodes: [...graph!.nodes, node] })); choose(node)
        }}>{capabilities.nodes.filter(node => node.type !== 'action').map(node => <MenuItem key={node.type} value={node.type}>{node.type}</MenuItem>)}</TextField>
      </Stack></CardContent></Card>
      <Card component="section" aria-label="Workflow canvas" variant="outlined" onDragOver={event => event.preventDefault()} onDrop={event => {
        event.preventDefault(); const identity = event.dataTransfer.getData('application/arty-action')
        const item = compatible.find(action => `${action.actionType}@${action.version}` === identity)
        if (item && (!item.requiredPermission || session.context?.permissions.includes(item.requiredPermission))) commit(() => addGraphAction(graph!, item, `step-${crypto.randomUUID()}`, capabilities))
      }}><CardContent><Stack spacing={2}><Typography variant="subtitle1">Workflow canvas</Typography>
        <Typography variant="body2" color="text.secondary">Drag actions onto this canvas. Drag a step onto another step to reorder the entry sequence. Connect the selected port by dragging its handle to a destination step.</Typography>
        <Box sx={{ position: 'relative', pr: 4 }}><ArtimationGraphConnections text={text} nodes={capabilities.nodes} />
        <Stack spacing={2}>
        {nodes.slice(0, capabilities.maximumNodes).map(node => <Box data-arty-node={node.id} key={node.id} draggable={editable} onDragStart={event => event.dataTransfer.setData('application/arty-node', node.id)}
          onDragOver={event => event.preventDefault()} onDrop={event => {
            const connector = event.dataTransfer.getData('application/arty-port'); const moved = event.dataTransfer.getData('application/arty-node')
            if (connector || moved) { event.preventDefault(); event.stopPropagation(); if (connector) link(node.id); else commit(() => reorderGraphSequence(graph!, graph!.entryNodeId, moved, node.id)) }
          }} sx={{ border: 1, borderColor: selected === node.id ? 'primary.main' : 'divider', borderRadius: 2, p: 1.5 }}>
          <Button fullWidth sx={{ justifyContent: 'flex-start', overflowWrap: 'anywhere' }} onClick={() => choose(node)}>{node.id}</Button>
          <Stack direction="row" sx={{ gap: 1, flexWrap: 'wrap' }}><Chip size="small" label={node.type} />{node.id === graph?.entryNodeId && <Chip size="small" color="primary" label="Entry" />}</Stack>
          {typeof node.actionType === 'string' && <Typography variant="body2" sx={{ mt: 1, overflowWrap: 'anywhere' }}>{node.actionType}</Typography>}
          {capabilities.nodes.find(item => item.type === node.type)?.ports.map(port => <Typography key={port.name} variant="body2" sx={{ mt: 1, overflowWrap: 'anywhere' }}>{port.name}: {JSON.stringify(node[port.name] ?? null)}</Typography>)}
        </Box>)}
        </Stack></Box>
        {nodes.length > capabilities.maximumNodes && <Alert severity="warning">This draft exceeds the server node limit. The Advanced Editor preserves the full source.</Alert>}
      </Stack></CardContent></Card>
      <Card variant="outlined"><CardContent><Stack spacing={2}><Typography variant="subtitle1">Step Inspector</Typography>
        {!chosen && <Typography color="text.secondary">Select a workflow step.</Typography>}
        {chosen && <>
          <Typography sx={{ overflowWrap: 'anywhere' }}>{chosen.id}</Typography>
          <Button disabled={!editable || graph.entryNodeId === chosen.id} onClick={() => commit(() => ({ ...graph!, entryNodeId: chosen.id }))}>Set entry step</Button>
          {(action?.inputs ?? controlInputs).map(input => <ActionInputField key={`${chosen.id}:${input.name}`} input={input}
            value={chosen[input.name]} disabled={!editable} onChange={value => applyInput(input.name, value)} onValidityChange={valid => {
              const key = `${chosen.id}:${input.name}`
              if (valid) invalidInputs.current.delete(key); else invalidInputs.current.add(key)
              onValidityChange?.(invalidInputs.current.size === 0)
            }} />)}
          <TextField select label="Failure behavior" value={String(chosen.failureBehavior ?? '')} disabled={!editable}
            onChange={event => applyInput('failureBehavior', event.target.value)}>{capabilities.failureBehaviors.map(value => <MenuItem key={value} value={value}>{value}</MenuItem>)}</TextField>
          {ports.length > 0 && <><TextField select label="Connection port" value={portName} disabled={!editable} onChange={event => setPortName(event.target.value)}>{ports.map(port => <MenuItem key={port.name} value={port.name}>{port.name}</MenuItem>)}</TextField>
            {ports.find(port => port.name === portName)?.kind === 'map' && <TextField label="Switch case key" value={mapKey} onChange={event => setMapKey(event.target.value)} />}
            <TextField select label="Destination step" value={target} disabled={!editable} onChange={event => setTarget(event.target.value)}>{graph.nodes.filter(node => node.id !== chosen.id).map(node => <MenuItem key={node.id} value={node.id}>{node.id}</MenuItem>)}</TextField>
            <Button disabled={!editable || !portName || !target} onClick={() => link(target)}>Connect steps</Button>
            <Box draggable={editable && Boolean(portName)} onDragStart={event => event.dataTransfer.setData('application/arty-port', `${chosen.id}:${portName}`)} sx={{ border: '1px dashed', borderColor: 'divider', p: 1.5 }}>Drag selected connection port</Box></>}
          <TextField multiline minRows={6} label="Advanced step configuration" value={advancedText} disabled={!editable} onChange={event => { setAdvanced(event.target.value); setAdvancedBase(JSON.stringify(chosen)) }} />
          <Button disabled={!editable} onClick={() => commit(() => {
            const value = JSON.parse(advancedText) as GraphNode
            if (!value || value.id !== chosen.id || value.type !== chosen.type) throw new Error('Preserve the selected step identity and type.')
            return { ...graph!, nodes: graph!.nodes.map(node => node.id === chosen.id ? value : node) }
          })}>Apply step configuration</Button>
          <Button color="warning" disabled={!editable || graph.entryNodeId === chosen.id} onClick={() => commit(() => removeGraphNode(graph!, chosen.id, capabilities))}>Remove step</Button>
        </>}
      </Stack></CardContent></Card>
    </Box>}
  </Stack>
}


function ActionInputField({ input, value, disabled, onChange, onValidityChange }: {
  input: ActionInput; value: unknown; disabled: boolean; onChange: (value: unknown) => void; onValidityChange: (valid: boolean) => void
}) {
  const serialized = typeof value === 'object' ? JSON.stringify(value) : String(value ?? '')
  const [edit, setEdit] = useState<{ base: string; text: string; invalid: boolean } | null>(null)
  const current = edit?.base === serialized ? edit : null
  const label = `${input.name}${input.required ? ' (required)' : ''}`
  if (input.valueType === 'boolean') return <TextField select label={label} disabled={disabled} value={value === undefined ? '' : String(value)}
    onChange={event => onChange(event.target.value === 'true')}><MenuItem value="true">True</MenuItem><MenuItem value="false">False</MenuItem></TextField>
  return <TextField label={label} disabled={disabled} type={input.valueType === 'integer' ? 'number' : 'text'}
    value={current?.text ?? serialized} error={Boolean(current?.invalid)} helperText={current?.invalid ? 'Enter valid JSON.' : input.valueType}
    slotProps={{ htmlInput: { maxLength: input.maximumLength ?? undefined, min: input.minimumInteger ?? undefined, max: input.maximumInteger ?? undefined } }}
    onChange={event => {
      const text = event.target.value
      if (input.valueType === 'json') {
        try { const parsed: unknown = JSON.parse(text); setEdit(null); onValidityChange(true); onChange(parsed) }
        catch { setEdit({ base: serialized, text, invalid: true }); onValidityChange(false) }
      } else onChange(input.valueType === 'integer' ? (text === '' ? null : Number(text)) : text)
    }} />
}
