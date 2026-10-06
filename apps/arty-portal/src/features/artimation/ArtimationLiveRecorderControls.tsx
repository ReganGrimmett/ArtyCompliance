import { useEffect, useRef, useState } from 'react'
import { Alert, Box, Button, Card, CardContent, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { queueLiveRecording, readLiveRecording, readRecording, type LiveRecordingCommand, type RecordedEntry, type RecordingState, type RecorderCapabilities } from '../../services/api/artimationRecorder'
import { useAuthoringMutation } from './useAuthoringMutation'
export default function ArtimationLiveRecorderControls({ target, recipe, recording, actions, onChange, editable }: {
  target: string; recipe: string; recording: RecordingState; actions: RecorderCapabilities['recordingActions']; onChange: (value: RecordingState) => void; editable: boolean
}) {
  const [command, setCommand] = useState<LiveRecordingCommand | null>(null)
  const [error, setError] = useState<string | null>(null); const [type, setType] = useState('')
  const [pendingDelivery, setPendingDelivery] = useState(false)
  const [inputs, setInputs] = useState<Record<string, string>>({}); const [value, setValue] = useState('')
  const request = useRef<{ expectedConcurrencyToken: string; action: RecordedEntry['action']; variablesJson: string } | null>(null)
  const mutation = useAuthoringMutation(); const selected = actions.find(action => action.actionType === type)
  const stopped = recording.state !== 'Recording'; const waiting = command?.state === 'Queued' || command?.state === 'Executing'
  useEffect(() => {
    if (stopped) return
    const controller = new AbortController(); let timer: ReturnType<typeof setTimeout> | undefined
    const poll = async () => {
      try {
        const live = await readLiveRecording(target, recipe, recording.sessionId, controller.signal)
        const state = await readRecording(target, recipe, recording.sessionId, controller.signal)
        if (controller.signal.aborted) return
        setCommand(live); onChange(state); setError(null)
        if (live?.commandId === request.current?.action.clientEventId) { request.current = null; setPendingDelivery(false); setValue('') }
      } catch { if (!controller.signal.aborted) { setCommand(null); setError('Live recorder status is unavailable. Refresh before sending another action.') } }
      if (!controller.signal.aborted) timer = setTimeout(() => void poll(), 2000)
    }
    void poll()
    return () => { controller.abort(); if (timer) clearTimeout(timer) }
  }, [target, recipe, recording.sessionId, stopped, onChange])
  const send = () => void mutation.run(async signal => {
    if (!request.current) {
      const values = Object.fromEntries(selected!.inputs.filter(input => inputs[input.name] ?? input.defaultValue).map(input => [input.name,
        type === 'browser.fill' && input.name === 'value' ? { $ref: `variables.${inputs.value.trim()}` } : inputs[input.name] ?? input.defaultValue]))
      request.current = { expectedConcurrencyToken: recording.concurrencyToken,
        action: { clientEventId: crypto.randomUUID(), sequence: recording.actionCount + 1, actionType: type, actionVersion: selected!.version, inputsJson: JSON.stringify(values) },
        variablesJson: type === 'browser.fill' ? JSON.stringify({ [inputs.value.trim()]: value }) : '{}' }
    }
    setPendingDelivery(true)
    const queued = await queueLiveRecording(target, recipe, recording.sessionId, request.current, signal)
    if (!signal.aborted) { setCommand(queued); setValue(''); request.current = null; setPendingDelivery(false) }
  })
  return <Card variant="outlined"><CardContent><Stack spacing={2}>
    <Typography variant="h6">Live Visual Recorder</Typography>
    <Alert severity="info">A dedicated Web runner opens an isolated browser for this session. Previews mask form controls. Password fields cannot be filled here; recorded fill actions retain only named variable references.</Alert>
    <Typography>{command ? `Browser action: ${command.state}` : 'Waiting for a Web runner and the first navigation action'}</Typography>
    {command?.frameBase64 && !stopped && <Box component="img" alt="Masked live browser preview" src={`data:image/png;base64,${command.frameBase64}`} sx={{ width: '100%', maxHeight: 650, objectFit: 'contain', border: 1, borderColor: 'divider' }} />}
    {command?.state === 'Failed' && <Alert severity="error">The browser action failed. Cancel this session and start a fresh recording; uncertain actions are never replayed.</Alert>}
    {!stopped && editable && command?.state !== 'Failed' && <>
      <TextField select label="Live browser action" value={type} disabled={waiting || mutation.busy || pendingDelivery} onChange={event => { setType(event.target.value); setInputs({}); setValue('') }}>
        <MenuItem value="" disabled>Select an action</MenuItem>{actions.map(action => <MenuItem key={`${action.actionType}:${action.version}`} value={action.actionType}>{action.label}</MenuItem>)}
      </TextField>
      {selected?.inputs.map(input => <TextField key={input.name} select={Boolean(input.options?.length)} label={type === 'browser.fill' && input.name === 'value' ? 'Saved value name' : input.displayLabel ?? input.name} value={inputs[input.name] ?? input.defaultValue ?? ''} required={input.required} disabled={waiting || mutation.busy || pendingDelivery}
        helperText={type === 'browser.fill' && input.name === 'value' ? 'Enter a reusable name such as policyName. The temporary value is never saved.' : input.helpText} onChange={event => setInputs(current => ({ ...current, [input.name]: event.target.value }))}>{input.options?.map(option => <MenuItem key={option} value={option}>{option}</MenuItem>)}</TextField>)}
      {type === 'browser.fill' && <TextField label="Temporary non-secret form value" value={value} disabled={waiting || mutation.busy || pendingDelivery} onChange={event => setValue(event.target.value)} helperText="Used only in this browser session. It is not saved in the Recipe or action history." />}
      <Button variant="contained" disabled={waiting || mutation.busy || !!error || (!pendingDelivery && (!selected || selected.inputs.some(input => input.required && !(inputs[input.name] ?? input.defaultValue ?? '').trim())))} onClick={send}>
        {pendingDelivery ? 'Retry original command delivery' : 'Execute and record action'}
      </Button>
    </>}
    {error && <Alert severity="error">{error}</Alert>}{mutation.message && <Alert severity="error">{mutation.message}</Alert>}
  </Stack></CardContent></Card>
}
