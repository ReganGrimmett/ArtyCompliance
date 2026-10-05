import GovernedScriptVersionPicker from './GovernedScriptVersionPicker'
import DragIndicatorRoundedIcon from '@mui/icons-material/DragIndicatorRounded'
import CodeRoundedIcon from '@mui/icons-material/CodeRounded'
import SearchRoundedIcon from '@mui/icons-material/SearchRounded'
import ArtimationGraphConnections from './ArtimationGraphConnections'
import { useState, useRef } from 'react'
import { Accordion, AccordionDetails, AccordionSummary, Alert, Box, Button, Card, CardContent, Chip, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { useArtySession } from '../../auth/ArtySessionContext'
import { apiClient } from '../../services/api/client'
import { authoringPath } from '../../services/api/artimationAuthoring'
import { useArtimationRead } from './useArtimationRead'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import { addGraphAction, connectGraphNodes, parseWorkflowGraph, removeGraphNode, reorderGraphSequence,
  type AuthoringCapabilities, type ActionInput, type GraphNode, type WorkflowGraph } from './artimationGraphModel'
const paletteLoader = async (target: string, signal: AbortSignal) => (await apiClient.get<AuthoringCapabilities>(`${authoringPath(target, 'recipes')}/capabilities`, { signal })).data
export default function ArtimationWorkflowDesigner({ text, onChange, runnerType, serviceType, editable, onValidityChange, compact = false, onTestStep, onSaveStep, saving = false }: {
  text: string; onChange: (text: string) => void; runnerType: string; serviceType: string; editable: boolean; onValidityChange?: (valid: boolean) => void; compact?: boolean; onTestStep?: (id: string) => void; onSaveStep?: () => Promise<boolean>; saving?: boolean
}) {
  const session = useArtySession(); const read = useArtimationRead(paletteLoader, true)
  const [search, setSearch] = useState('')
  const [selected, setSelected] = useState<string | null>(null); const [portName, setPortName] = useState('')
  const [target, setTarget] = useState(''); const [mapKey, setMapKey] = useState(''); const [error, setError] = useState<string | null>(null)
  const invalidInputs = useRef(new Set<string>()); const [inputsValid, setInputsValid] = useState(true)
  const [advanced, setAdvanced] = useState(''); const [advancedBase, setAdvancedBase] = useState('')
  let graph: WorkflowGraph | null = null
  try { graph = parseWorkflowGraph(text) } catch { /* Preserve invalid/legacy source for the Advanced Editor. */ }
  const chosen = graph?.nodes.find(node => node.id === selected)
  const capabilities = read.data
  const commit = (operation: () => WorkflowGraph) => {
    if (!editable) return
    try { const next = operation(); onChange(JSON.stringify(next, null, 2)); const updated = next.nodes.find(node => node.id === selected); if (updated) { setAdvanced(JSON.stringify(updated, null, 2)); setAdvancedBase(JSON.stringify(updated)) }; setError(null) } catch (failure) { setError(failure instanceof Error ? failure.message : 'The graph edit could not be applied.') }
  }
  const choose = (node: GraphNode) => { invalidInputs.current.clear(); setInputsValid(true); onValidityChange?.(true); setSelected(node.id); setAdvanced(JSON.stringify(node, null, 2)); setAdvancedBase(JSON.stringify(node)); setPortName(''); setError(null) }
  const advancedText = chosen && advancedBase !== JSON.stringify(chosen) ? JSON.stringify(chosen, null, 2) : advanced
  const ports = capabilities?.nodes.find(item => item.type === chosen?.type)?.ports ?? []
  const link = (destination: string) => {
    const port = ports.find(item => item.name === portName)
    if (!graph || !chosen || !port) { setError('Select the source node and a connection port.'); return }
    commit(() => connectGraphNodes(graph!, chosen.id, port, destination, mapKey))
  }
  const compatible = capabilities?.actions.filter(action => action.supportedRunnerTypes.includes(runnerType) &&
    (action.serviceTypePrefixes.length === 0 || action.serviceTypePrefixes.some(prefix => serviceType.startsWith(prefix)))) ?? []
  const applyInput = (name: string, value: unknown) => commit(() => ({ ...graph!, nodes: graph!.nodes.map(node => node.id === chosen?.id ? Object.fromEntries(Object.entries({ ...node, [name]: value }).filter(([key, input]) => key !== 'frameSelector' || input !== '')) as GraphNode : node) }))
  const controlInputs = capabilities?.nodes.find(item => item.type === chosen?.type)?.inputs ?? []
  const action = capabilities?.actions.find(item => item.actionType === chosen?.actionType && item.version === chosen?.actionVersion)
  const ordered = graph?.nodes.find(node => node.id === graph?.entryNodeId)?.children
  const nodes = graph ? (Array.isArray(ordered) ? [...graph.nodes].sort((left, right) => {
    const a = ordered.indexOf(left.id); const b = ordered.indexOf(right.id); return (a < 0 ? -1 : a) - (b < 0 ? -1 : b)
  }) : graph.nodes) : []
  return <Stack spacing={2}>
    {!compact && <Typography variant="h6">Workflow Designer</Typography>}<AuthoringReadState {...read} />
    {error && <Alert severity="error">{error}</Alert>}
    {!graph && <Alert severity="info">The current source is not a typed graph. Keep editing it in the Advanced Editor or initialize a new graph explicitly.</Alert>}
    {!graph && editable && capabilities && <Button onClick={() => onChange(JSON.stringify({ graphVersion: capabilities.schemaVersion, entryNodeId: 'root', variables: [], outputs: [], nodes: [{ id: 'root', type: 'sequence', children: [] }] }, null, 2))}>Initialize typed graph</Button>}
    {graph && capabilities && <Box sx={{ display: 'grid', gap: compact ? 1 : 2, alignItems: compact ? 'stretch' : 'start', gridTemplateColumns: { xs: '1fr', md: 'minmax(0, 1fr) minmax(0, 1fr)', lg: compact ? 'minmax(0, 1fr) minmax(0, 1fr) minmax(0, 1.3fr)' : 'minmax(0, .95fr) minmax(0, 1fr) minmax(0, 1.3fr)' } }}>
      <Card variant="outlined" sx={{ borderRadius: '12px' }}><CardContent sx={{ p: 1.5 }}><Stack spacing={1.5}><Box><Typography component="h3" variant="subtitle1" sx={{ fontWeight: 800 }}>Available Steps</Typography><Typography variant="body2" color="text.secondary">Drag and drop steps to build your collection workflow.</Typography></Box>
        <TextField size="small" label="Search steps" value={search} onChange={event => setSearch(event.target.value)} slotProps={{ input: { startAdornment: <SearchRoundedIcon color="action" sx={{ mr: 1 }} /> } }} />
        <Box sx={{ maxHeight: compact ? 340 : 530, overflowY: 'auto', pr: .5 }}>
        {[...new Set(compatible.map(item => item.category))].map(category => {
          const items = compatible.filter(item => item.category === category && `${item.label} ${item.actionType}`.toLowerCase().includes(search.toLowerCase()))
          return items.length ? <Box key={category} sx={{ mb: 1.5 }}><Typography variant="subtitle2" sx={{ fontWeight: 750, mb: .75 }}>{category} ({items.length})</Typography><Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: 'repeat(2,minmax(0,1fr))', md: '1fr', xl: 'repeat(2,minmax(0,1fr))' }, gap: .75 }}>
          {items.map(item => {
            const permitted = !item.requiredPermission || session.context?.permissions.includes(item.requiredPermission)
            const enabled = editable && permitted && item.isAuthorable && item.enabledForPublication
            const identity = `${item.actionType}@${item.version}`
            return <Box key={identity} sx={{ minWidth: 0 }}>
              <Button fullWidth variant="outlined" disabled={!enabled} draggable={enabled} data-arty-action={identity}
                onDragStart={event => { event.stopPropagation(); event.dataTransfer.effectAllowed = 'copy'; event.dataTransfer.setData('application/arty-action', identity) }}
                sx={{ justifyContent: 'flex-start', textAlign: 'left', borderColor: 'divider', bgcolor: 'action.hover', borderRadius: '8px', minHeight: 50, p: 1, gap: 1, color: 'text.primary' }}
                onClick={() => commit(() => addGraphAction(graph!, item, `step-${crypto.randomUUID()}`, capabilities))}><CodeRoundedIcon sx={{ fontSize: 20, flexShrink: 0 }} /><Typography component="span" variant="body2" sx={{ fontWeight: 650, lineHeight: 1.25 }}>{item.label}</Typography></Button>
              {!enabled && item.availabilityReason && <Typography variant="caption" color="text.secondary">{item.availabilityReason}</Typography>}
            </Box>
          })}</Box></Box> : null
        })}</Box>
        <Accordion disableGutters defaultExpanded={!compact} sx={{ boxShadow: 'none', '&:before': { display: 'none' } }}><AccordionSummary><Typography variant="body2" sx={{ fontWeight: 650 }}>Advanced workflow controls</Typography></AccordionSummary><AccordionDetails sx={{ p: 0 }}><TextField size="small" fullWidth select label="Add control node" value="" disabled={!editable || graph.nodes.length >= capabilities.maximumNodes} onChange={event => {
          const descriptor = capabilities.nodes.find(item => item.type === event.target.value)
          if (!descriptor || !graph) return
          const node: GraphNode = { id: `step-${crypto.randomUUID()}`, type: descriptor.type }
          for (const port of descriptor.ports) node[port.name] = port.kind === 'list' ? [] : port.kind === 'map' ? {} : ''
          commit(() => ({ ...graph!, nodes: [...graph!.nodes, node] })); choose(node)
        }}>{capabilities.nodes.filter(node => node.type !== 'action').map(node => <MenuItem key={node.type} value={node.type}>{node.type}</MenuItem>)}</TextField></AccordionDetails></Accordion>
      </Stack></CardContent></Card>
      <Card component="section" aria-label="Workflow canvas" variant="outlined" sx={{ borderRadius: '12px' }} onDragOver={event => { event.preventDefault() }} onDrop={event => {
        event.preventDefault(); const identity = event.dataTransfer.getData('application/arty-action')
        const item = compatible.find(action => `${action.actionType}@${action.version}` === identity)
        if (item && (!item.requiredPermission || session.context?.permissions.includes(item.requiredPermission))) commit(() => addGraphAction(graph!, item, `step-${crypto.randomUUID()}`, capabilities))
      }}><CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}><Stack spacing={1.25}><Typography component="h3" variant="subtitle1" sx={{ fontWeight: 800 }}>Ordered Collection Workflow</Typography>
        <Typography variant="body2" color="text.secondary">Arrange steps in execution order. Drag to reorder; select a step to edit its settings.</Typography>
        <Box sx={{ position: 'relative', pr: 4 }}><ArtimationGraphConnections text={text} nodes={capabilities.nodes} />
        <Stack spacing={1}>
        {nodes.slice(0, capabilities.maximumNodes).map(node => <Box data-arty-node={node.id} key={node.id} draggable={editable} onDragStart={event => event.dataTransfer.setData('application/arty-node', node.id)}
          onDragOver={event => { event.preventDefault() }} onDrop={event => {
            const connector = event.dataTransfer.getData('application/arty-port'); const moved = event.dataTransfer.getData('application/arty-node')
            if (connector || moved) { event.preventDefault(); event.stopPropagation(); if (connector) link(node.id); else commit(() => reorderGraphSequence(graph!, graph!.entryNodeId, moved, node.id)) }
          }} sx={{ border: 1, borderColor: selected === node.id ? 'primary.main' : 'divider', bgcolor: selected === node.id ? 'action.hover' : 'background.paper', borderRadius: '8px', p: .75 }}>
                    <Button fullWidth aria-label={node.id} sx={{ justifyContent: 'flex-start', overflowWrap: 'anywhere', gap: 1, color: 'text.primary' }} onClick={() => choose(node)}><DragIndicatorRoundedIcon color="action" sx={{ fontSize: 18 }} /><Box component="span" sx={{ borderRadius: '50%', bgcolor: 'action.hover', width: 28, height: 28, display: 'grid', placeItems: 'center', flexShrink: 0 }}>{node.id === graph?.entryNodeId ? '•' : Math.max(1, nodes.filter(value => value.type === 'action').findIndex(value => value.id === node.id) + 1)}</Box><Box component="span" sx={{ textAlign: 'left' }}><Typography component="span" variant="body2" sx={{ fontWeight: 750, display: 'block' }}>{capabilities.actions.find(value => value.actionType === node.actionType && value.version === node.actionVersion)?.label ?? node.type}</Typography><Typography component="span" variant="caption" color="text.secondary" sx={{ display: 'block' }}>{compact ? String(node.actionType ?? 'Workflow control') : node.id}</Typography></Box></Button>
          {(!compact || selected === node.id) && <><Stack direction="row" sx={{ gap: 1, flexWrap: 'wrap' }}><Chip size="small" label={node.type} />{node.id === graph?.entryNodeId && <Chip size="small" color="primary" label="Entry" />}</Stack>
          {typeof node.actionType === 'string' && <Typography variant="body2" sx={{ mt: 1, overflowWrap: 'anywhere' }}>{node.actionType}</Typography>}
          {capabilities.nodes.find(item => item.type === node.type)?.ports.map(port => <Typography key={port.name} variant="body2" sx={{ mt: 1, overflowWrap: 'anywhere' }}>{port.name}: {JSON.stringify(node[port.name] ?? null)}</Typography>)}</>}
        </Box>)}
        </Stack></Box>
        {editable && <Box sx={{ border: '1px dashed', borderColor: 'primary.light', borderRadius: '8px', p: 2, textAlign: 'center', bgcolor: 'action.hover' }}><Typography variant="body2" color="text.secondary">Drag steps here or choose from the left panel</Typography></Box>}
        {nodes.length > capabilities.maximumNodes && <Alert severity="warning">This draft exceeds the server node limit. The Advanced Editor preserves the full source.</Alert>}
      </Stack></CardContent></Card>
      <Card variant="outlined" sx={{ borderRadius: '12px', gridColumn: { md: '1 / -1', lg: 'auto' } }}><CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}><Stack spacing={1.5}><Box><Typography component="h3" variant="subtitle1" sx={{ fontWeight: 800 }}>Edit Step Settings</Typography><Typography variant="body2" color="text.secondary">Step Inspector</Typography></Box>
        {!chosen && <Typography color="text.secondary">Select a workflow step.</Typography>}
        {chosen && <>
          <Typography sx={{ overflowWrap: 'anywhere', fontWeight: 750 }}>{compact ? action?.label ?? chosen.type : chosen.id}</Typography>
          {chosen.actionType === 'script.powershell' && <GovernedScriptVersionPicker key={chosen.id} definitionId={String(chosen.scriptDefinitionId ?? '')} versionId={String(chosen.scriptVersionId ?? '')} disabled={!editable} select={version => commit(() => ({ ...graph!, nodes: graph!.nodes.map(node => node.id === chosen.id ? { ...node, scriptOwnerOrganizationId: session.context!.targetOrganizationId, scriptDefinitionId: version.scriptDefinitionId, scriptVersionId: version.scriptVersionId, parameters: node.scriptVersionId === version.scriptVersionId ? node.parameters ?? {} : {} } : node) }))} />}
          {(action?.inputs ?? controlInputs).map(input => <ActionInputField key={`${chosen.id}:${input.name}`} input={input}
            value={chosen[input.name]} disabled={!editable} onChange={value => applyInput(input.name, value)} onValidityChange={valid => {
              const key = `${chosen.id}:${input.name}`
              if (valid) invalidInputs.current.delete(key); else invalidInputs.current.add(key)
              setInputsValid(invalidInputs.current.size === 0); onValidityChange?.(invalidInputs.current.size === 0)
            }} />)}
          <TextField size="small" select label="Failure behavior" value={String(chosen.failureBehavior ?? '')} disabled={!editable}
            onChange={event => applyInput('failureBehavior', event.target.value)}>{capabilities.failureBehaviors.map(value => <MenuItem key={value} value={value}>{value}</MenuItem>)}</TextField>
          <Accordion disableGutters defaultExpanded={!compact} sx={{ boxShadow: 'none', '&:before': { display: 'none' } }}><AccordionSummary><Typography variant="body2" sx={{ fontWeight: 650 }}>Advanced Settings</Typography></AccordionSummary><AccordionDetails sx={{ p: 0 }}><Stack spacing={1.5}><Button disabled={!editable || graph.entryNodeId === chosen.id} onClick={() => commit(() => ({ ...graph!, entryNodeId: chosen.id }))}>Set entry step</Button>
          {ports.length > 0 && <><TextField size="small" select label="Connection port" value={portName} disabled={!editable} onChange={event => setPortName(event.target.value)}>{ports.map(port => <MenuItem key={port.name} value={port.name}>{port.name}</MenuItem>)}</TextField>
            {ports.find(port => port.name === portName)?.kind === 'map' && <TextField label="Switch case key" value={mapKey} onChange={event => setMapKey(event.target.value)} />}
            <TextField size="small" select label="Destination step" value={target} disabled={!editable} onChange={event => setTarget(event.target.value)}>{graph.nodes.filter(node => node.id !== chosen.id).map(node => <MenuItem key={node.id} value={node.id}>{node.id}</MenuItem>)}</TextField>
            <Button disabled={!editable || !portName || !target} onClick={() => link(target)}>Connect steps</Button>
            <Box draggable={editable && Boolean(portName)} onDragStart={event => event.dataTransfer.setData('application/arty-port', `${chosen.id}:${portName}`)} sx={{ border: '1px dashed', borderColor: 'divider', p: 1.5 }}>Drag selected connection port</Box></>}
          <TextField multiline minRows={6} label="Advanced step configuration" value={advancedText} disabled={!editable} onChange={event => { setAdvanced(event.target.value); setAdvancedBase(JSON.stringify(chosen)) }} />
          <Button disabled={!editable} onClick={() => commit(() => {
            const value = JSON.parse(advancedText) as GraphNode
            if (!value || value.id !== chosen.id || value.type !== chosen.type) throw new Error('Preserve the selected step identity and type.')
            return { ...graph!, nodes: graph!.nodes.map(node => node.id === chosen.id ? value : node) }
          })}>Apply step configuration</Button>
          </Stack></AccordionDetails></Accordion>
          <Stack direction="row" useFlexGap sx={{ gap: 1, flexWrap: 'wrap', justifyContent: 'flex-end' }}>{chosen.type === 'action' && onTestStep && <Button variant="outlined" sx={{ color: 'primary.dark' }} onClick={() => onTestStep(chosen.id)}>Test Step</Button>}{onSaveStep && <Button variant="contained" disabled={!editable || saving || !inputsValid} onClick={() => void onSaveStep()}>Save Step</Button>}</Stack>
          <Button variant="outlined" color="inherit" disabled={!editable || graph.entryNodeId === chosen.id} onClick={() => commit(() => removeGraphNode(graph!, chosen.id, capabilities))}>Remove step</Button>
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
  if (input.valueType === 'boolean') return <TextField size="small" select label={label} disabled={disabled} value={value === undefined ? '' : String(value)}
    onChange={event => onChange(event.target.value === 'true')}><MenuItem value="true">True</MenuItem><MenuItem value="false">False</MenuItem></TextField>
  return <TextField size="small" label={label} disabled={disabled} multiline={input.name === 'contextSelectors'} minRows={input.name === 'contextSelectors' ? 3 : undefined} type={input.valueType === 'integer' ? 'number' : 'text'}
    value={current?.text ?? serialized} error={Boolean(current?.invalid)} helperText={current?.invalid ? 'Enter valid JSON.' : input.name === 'frameSelector' ? 'Optional CSS selector for one visible iframe on approved hosts. Leave blank for the main page.' : input.name === 'contextSelectors' ? 'One to four unique visible context selectors, one per line. All anchors must fit in the viewport.' : input.valueType}
    slotProps={{ formHelperText: { sx: { '&.Mui-disabled': { color: 'text.secondary' } } }, htmlInput: { maxLength: input.maximumLength ?? undefined, min: input.minimumInteger ?? undefined, max: input.maximumInteger ?? undefined } }}
    onChange={event => {
      const text = event.target.value
      if (input.valueType === 'json') {
        try { const parsed: unknown = JSON.parse(text); setEdit(null); onValidityChange(true); onChange(parsed) }
        catch { setEdit({ base: serialized, text, invalid: true }); onValidityChange(false) }
      } else onChange(input.valueType === 'integer' ? (text === '' ? null : Number(text)) : text)
    }} />
}
