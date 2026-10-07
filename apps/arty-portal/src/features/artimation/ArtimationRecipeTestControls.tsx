import { useCallback, useRef, useState } from 'react'
import { Accordion, AccordionDetails, AccordionSummary, Alert, Button, Card, CardContent, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P } from '../../auth/permissions'
import { cancelRecipeTest, prepareRecipeTest, queueArtifactRecipeTest, queueRecipeTest, readRecipeTests, type RecipeTestPlan, type RecipeTestRun, type TestMode } from '../../services/api/artimationRecipeTests'
import ArtimationTestConnectionPicker, { type ConnectionSelection } from './ArtimationTestConnectionPicker'
import { canAuthorArtimation } from './artimationWorkspaceModel'
import { useArtimationRead } from './useArtimationRead'
import { useAuthoringMutation } from './useAuthoringMutation'
import { AuthoringReadState } from './ArtimationAuthoringShared'
import ArtimationRecipeTestOutputs from './ArtimationRecipeTestOutputs'
import { friendlyRecipeNodeLabel, friendlyStepLabel, friendlyTestModeLabel, type RecipeDisplayNode } from './artimationDisplayLabels'
const modes: { value: TestMode; label: string }[] = (['Step', 'Branch', 'From', 'Through', 'Run'] as TestMode[])
  .map(value => ({ value, label: friendlyTestModeLabel(value) }))
const activeRecipeTests = (runs: RecipeTestRun[]) => runs.some(run => ['Queued', 'Running'].includes(run.state))
export default function ArtimationRecipeTestControls({ recipeId, token, recipeJson, serviceType, ready, retired, initialMode = 'Run', initialNodeId = '', compact = false, artifactId }: {
  recipeId: string; token: string; recipeJson: string; serviceType: string; ready: boolean; retired: boolean; initialMode?: TestMode; initialNodeId?: string; compact?: boolean; artifactId?: string
}) {
  const session = useArtySession(); const target = session.context!.targetOrganizationId
  const canTest = !retired && canAuthorArtimation(session.context, P.artimationValidationTest)
  const canConnect = canAuthorArtimation(session.context, P.artimationConnectionView)
  const [mode, setMode] = useState<TestMode>(initialMode); const [nodeId, setNodeId] = useState(initialNodeId)
  const [selection, setSelection] = useState<{ service: string; value: ConnectionSelection }>({ service: serviceType, value: { connectionId: '', connectionVersionId: '' } })
  const connection = selection.service === serviceType ? selection.value : { connectionId: '', connectionVersionId: '' }
  const [variables, setVariables] = useState('{}'); const [timeout, setTimeout] = useState(artifactId ? '600' : '120')
  const [planned, setPlanned] = useState<{ key: string; value: RecipeTestPlan } | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const originalRequest = useRef<{ key: string; id: string } | null>(null)
  const mutation = useAuthoringMutation()
  const selected = mode === 'Run' ? null : nodeId || null
  const key = JSON.stringify([token, mode, selected, ready])
  const plan = ready && planned?.key === key ? planned.value : null
  const loader = useCallback((owner: string, signal: AbortSignal) => readRecipeTests(owner, recipeId, signal), [recipeId])
  const runs = useArtimationRead(loader, true, recipeId, { intervalMs: 5000, while: activeRecipeTests })
  let nodes: RecipeDisplayNode[] = []
  try {
    const parsed = JSON.parse(recipeJson)
    if (Array.isArray(parsed.nodes)) {
      nodes = parsed.nodes.filter((node: { id?: unknown; type?: unknown }) => typeof node?.id === 'string' && typeof node.type === 'string')
      const rootChildren = nodes.find(node => node.id === parsed.entryNodeId) as RecipeDisplayNode & { children?: string[] } | undefined
      if (Array.isArray(rootChildren?.children)) nodes.sort((left, right) => rootChildren.children!.indexOf(left.id) - rootChildren.children!.indexOf(right.id))
    }
  } catch { /* Saved graph validation owns the diagnostic. */ }
  const testNodes = nodes.filter(node => node.type !== 'sequence')
  const describeNode = (id: string | null | undefined, actionType?: string | null) => {
    const node = testNodes.find(item => item.id === id)
    if (node) return friendlyRecipeNodeLabel(node)
    return friendlyStepLabel(actionType ?? '')
  }
  let inputs: Record<string, unknown> | null = null
  try { const value = JSON.parse(variables); if (value && typeof value === 'object' && !Array.isArray(value)) inputs = value } catch { /* Preserve typed input until valid. */ }
  const duration = Number(timeout); const durationValid = Number.isInteger(duration) && duration >= 1 && duration <= 600
  return <Card variant="outlined"><CardContent sx={compact ? { p: 1.5, '&:last-child': { pb: 1.5 } } : undefined}><Stack spacing={compact ? 1.5 : 2}>
    <Typography variant="h6" sx={compact ? { fontSize: 18, fontWeight: 800 } : undefined}>{artifactId ? 'Workflow tests' : 'Saved Recipe tests'}</Typography>
    <Typography variant="body2" color="text.secondary">{artifactId ? 'Test runs check the saved workflow in an isolated session. They do not publish changes or create compliance evidence.' : 'Tests execute the saved Recipe in an isolated runner session. They do not publish the Recipe or collect compliance evidence.'}</Typography>
    {!ready && <Alert severity="info">Save a valid server checkpoint before preparing or running a test.</Alert>}
    {canTest && <>
      <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
        <TextField size={compact ? 'small' : 'medium'} select fullWidth label="Test mode" value={mode} disabled={mutation.busy} onChange={event => { setMode(event.target.value as TestMode); setNotice(null) }}>
          {modes.map(item => <MenuItem key={item.value} value={item.value}>{item.label}</MenuItem>)}
        </TextField>
        {mode !== 'Run' && <TextField size={compact ? 'small' : 'medium'} select fullWidth label="Test starting or ending step" value={testNodes.some(node => node.id === nodeId) ? nodeId : ''} disabled={mutation.busy} onChange={event => { setNodeId(event.target.value); setNotice(null) }}>
          {testNodes.map((node, index) => <MenuItem key={node.id} value={node.id}>{artifactId ? `${index + 1}. ${friendlyRecipeNodeLabel(node)}` : `${node.id} · ${node.type}`}</MenuItem>)}
        </TextField>}
      </Stack>
      {(mode === 'From' || mode === 'Through') && <Typography variant="body2">Range tests require a direct step boundary in the root sequence. The server verifies the selected scope.</Typography>}
      {!artifactId && <Button sx={{ alignSelf: 'flex-start' }} disabled={mutation.busy || !ready || mode !== 'Run' && !selected} onClick={() => void mutation.run(async signal => {
        const value = await prepareRecipeTest(target, recipeId, token, mode, selected, signal)
        if (!signal.aborted) { setPlanned({ key, value }); setNotice(null) }
      })}>Prepare saved test scope</Button>}
      {plan && <Alert severity="info">Prepared {modes.find(item => item.value === mode)!.label}: {plan.scope.nodeIds.join(', ')}</Alert>}
      {!artifactId && (canConnect ? <ArtimationTestConnectionPicker key={serviceType} value={connection} onChange={value => setSelection({ service: serviceType, value })} disabled={mutation.busy} serviceType={serviceType} />
        : <Alert severity="info">Connection view permission is required to select an approved test Connection.</Alert>)}
      <Accordion disableGutters defaultExpanded={!compact} sx={{ boxShadow: 'none', '&:before': { display: 'none' } }}><AccordionSummary><Typography variant="body2" sx={{ fontWeight: 650 }}>Advanced test inputs</Typography></AccordionSummary><AccordionDetails><Stack spacing={1.5}>
      <TextField size={compact ? 'small' : 'medium'} fullWidth label="Test variable values" multiline minRows={3} value={variables} disabled={mutation.busy} error={!inputs} helperText="Use a JSON object matching the saved Recipe variables. Never enter credentials." onChange={event => setVariables(event.target.value)} />
      <TextField size={compact ? 'small' : 'medium'} fullWidth label="Test timeout in seconds" type="number" value={timeout} disabled={mutation.busy} error={!durationValid} onChange={event => setTimeout(event.target.value)} />
      </Stack></AccordionDetails></Accordion>
      <Button variant="contained" disabled={mutation.busy || !ready || mode !== 'Run' && !selected || !inputs || !durationValid || !artifactId && (!plan || !canConnect || !connection.connectionId || !connection.connectionVersionId)}
        onClick={() => void mutation.run(async signal => {
          const identity = JSON.stringify([token, mode, selected, connection, inputs, duration])
          if (originalRequest.current?.key !== identity) originalRequest.current = { key: identity, id: crypto.randomUUID() }
          const run = artifactId ? await queueArtifactRecipeTest(target, artifactId, { requestId: originalRequest.current.id, expectedConcurrencyToken: token, mode, nodeId: selected, initialVariables: inputs!, timeoutSeconds: duration }, signal, recipeId) : await queueRecipeTest(target, recipeId, { requestId: originalRequest.current.id, expectedConcurrencyToken: token, mode, nodeId: selected,
            ...connection, initialVariables: inputs!, timeoutSeconds: duration }, signal)
          if (!signal.aborted) { originalRequest.current = null; setNotice(`Test request accepted: ${run.state}.`); runs.reload() }
        })}>{artifactId ? '' : 'Queue '}{modes.find(item => item.value === mode)!.label}</Button>
    </>}
    {mutation.message && <Alert severity="error">{mutation.message}</Alert>}
    {notice && <Alert severity="info">{notice}</Alert>}
    <Stack direction="row" sx={{ justifyContent: 'space-between' }}><Typography variant="subtitle1">Recent test runs</Typography><Button onClick={runs.reload} sx={{ color: 'primary.dark' }}>{artifactId ? 'Refresh test runs' : 'Refresh Recipe tests'}</Button></Stack>
    <AuthoringReadState {...runs} />{runs.data?.length === 0 && <Typography color="text.secondary">{artifactId ? 'No workflow tests have been requested.' : 'No tests have been requested for this Recipe.'}</Typography>}
    {runs.data?.map(run => <Card key={run.id} variant="outlined"><CardContent><Stack spacing={1}>
      <Typography>{modes.find(item => item.value === run.mode)?.label ?? run.mode} · {run.state}{run.cancellationRequested ? ' · Cancellation requested' : ''}</Typography>
      <Typography variant="body2">Requested {new Date(run.createdAtUtc).toLocaleString()}{run.nodeId ? ` · ${artifactId ? describeNode(run.nodeId) : `Step ${run.nodeId}`}` : ''}</Typography>
      {run.state === 'Queued' && <Alert severity="info">{artifactId ? 'Waiting for an available secure browser. This view refreshes automatically.' : 'Waiting for an available authorized runner. Other executions or runner recovery can delay browser startup. This view refreshes automatically.'}</Alert>}
      {run.startedAtUtc && <Typography variant="body2">Started {new Date(run.startedAtUtc).toLocaleString()}</Typography>}
      {run.progress && <Typography variant="body2">{run.progress.completedActions} completed / {run.progress.admittedActions} admitted actions</Typography>}
      {run.progress?.activeSteps.map(step => <Alert severity="info" key={step.nodeId + step.startedAtUtc}>Current step: {artifactId ? describeNode(step.nodeId, step.actionType) : `${step.nodeId} · ${step.actionType}`}{step.actionType === 'browser.authenticate-microsoft' ? ' · Complete Microsoft sign-in in the secure browser window.' : ''}</Alert>)}
      {run.state === 'Running' && <Typography variant="body2" color="text.secondary">{artifactId ? 'The secure browser is running the saved workflow. Status updates appear here.' : 'Chromium runs on the runner computer. Interactive Microsoft authentication opens a window there; unattended execution may use a hidden browser. Watch execution status here.'}</Typography>}
      {run.state === 'InDoubt' && <Alert severity="warning">The runner could not verify the final action result. Unverified captures are withheld. Review the failed step before starting a new test.</Alert>}
      {run.completedAtUtc && <Typography variant="body2">Completed {new Date(run.completedAtUtc).toLocaleString()}</Typography>}
      {run.failureCode && <Alert severity="warning">{artifactId ? 'The test needs attention. Review the failed step and try again.' : run.failureCode}</Alert>}
      {run.failedNodeId && <Alert severity="warning">Failed step: {artifactId ? describeNode(run.failedNodeId, run.failedActionType) : `${run.failedNodeId}${run.failedActionType ? ` · ${run.failedActionType}@${run.failedActionVersion}` : ''}${run.failedActionCode ? ` · ${run.failedActionCode}` : ''}`}</Alert>}
      <ArtimationRecipeTestOutputs key={target + run.id} target={target} recipe={recipeId} run={run} />
      {run.completionFingerprint && <Typography variant="body2" sx={{ overflowWrap: 'anywhere' }}>{artifactId ? 'Completion receipt verified.' : `Completion receipt: ${run.completionFingerprint}`}</Typography>}
      {canTest && ['Queued', 'Running'].includes(run.state) && !run.cancellationRequested && <Button sx={{ alignSelf: 'flex-start' }} disabled={mutation.busy} onClick={() => void mutation.run(async signal => {
        await cancelRecipeTest(target, recipeId, run, signal); if (!signal.aborted) runs.reload()
      })}>{artifactId ? 'Cancel test' : 'Cancel Recipe test'}</Button>}
    </Stack></CardContent></Card>)}
  </Stack></CardContent></Card>
}
