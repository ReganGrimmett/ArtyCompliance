import { useCallback, useState } from 'react'
import { Alert, Button, Card, CardContent, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { readRecipeList } from '../../services/api/artimationAuthoring'
import { copyArtifactRecipeSteps } from '../../services/api/artifactAutomationExperience'
import { useArtimationRead } from './useArtimationRead'
import { useAuthoringMutation } from './useAuthoringMutation'

type Props = {
  artifactId: string
  artifactToken: string
  configurationToken: string
  recipeId: string
  recipeToken: string
  editable: boolean
  reload: () => void
}

export default function ArtifactRecipeBaselineCopy(props: Props) {
  const [query, setQuery] = useState('')
  const [selectedId, setSelectedId] = useState('')
  const [confirmOpen, setConfirmOpen] = useState(false)
  const mutation = useAuthoringMutation()
  const loader = useCallback((target: string, signal: AbortSignal) => readRecipeList(target, signal, 0, query), [query])
  const inventory = useArtimationRead(loader, props.editable, query)
  const available = inventory.data?.items.filter(item => item.state.id !== props.recipeId && item.state.status !== 'Retired') ?? []
  const selected = available.find(item => item.state.id === selectedId)

  return <Card variant="outlined" sx={{ borderRadius: '12px', boxShadow: 'none' }}>
    <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}><Stack spacing={1.25}>
      <Typography variant="h6" sx={{ fontWeight: 800, fontSize: 18 }}>Start from an existing automation</Typography>
      <Typography variant="body2" color="text.secondary">Copy its collection steps into this Artifact as a starting point. The automations remain separate, and later changes do not affect each other.</Typography>
      <TextField size="small" label="Find an automation" value={query} disabled={!props.editable || mutation.busy}
        onChange={event => { setQuery(event.target.value); setSelectedId('') }} />
      <TextField select size="small" label="Automation to copy" value={selectedId} disabled={!props.editable || mutation.busy || inventory.loading}
        onChange={event => setSelectedId(event.target.value)}>
        <MenuItem value="" disabled>{inventory.loading ? 'Loading automations…' : available.length ? 'Select an automation' : 'No other automations found'}</MenuItem>
        {available.map(item => <MenuItem key={item.state.id} value={item.state.id}>{item.name}</MenuItem>)}
      </TextField>
      {inventory.error && <Alert severity="warning">Existing automations could not be loaded. Reload and try again.</Alert>}
      {mutation.message && <Alert severity="warning">{mutation.message}</Alert>}
      <Button variant="outlined" disabled={!selected || mutation.busy || !props.editable} onClick={() => setConfirmOpen(true)}>Copy steps</Button>
    </Stack></CardContent>
    <Dialog open={confirmOpen} onClose={() => setConfirmOpen(false)} fullWidth maxWidth="sm">
      <DialogTitle>Replace the current Builder steps?</DialogTitle>
      <DialogContent><Typography>ARTY will copy the steps from <strong>{selected?.name}</strong> into this Artifact’s automation. The source automation will not change.</Typography></DialogContent>
      <DialogActions><Button onClick={() => setConfirmOpen(false)}>Cancel</Button><Button variant="contained" disabled={!selected || mutation.busy} onClick={() => {
        if (!selected) return
        void mutation.run(async signal => {
          await copyArtifactRecipeSteps(selected.state.ownerOrganizationId!, props.artifactId, props.artifactToken,
            props.configurationToken, props.recipeToken, selected.state.id, selected.state.concurrencyToken, signal)
          if (!signal.aborted) { setConfirmOpen(false); setSelectedId(''); props.reload() }
        })
      }}>Copy and replace steps</Button></DialogActions>
    </Dialog>
  </Card>
}
