import { useEffect, useRef, useState } from 'react'
import { Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, Stack, Typography } from '@mui/material'
import { downloadRecipeTestOutput, type RecipeTestRun, type RecipeTestOutput } from '../../services/api/artimationRecipeTests'
import { useAuthoringMutation } from './useAuthoringMutation'

export default function ArtimationRecipeTestOutputs({ target, recipe, run }: { target: string; recipe: string; run: RecipeTestRun }) {
  const mutation = useAuthoringMutation()
  const previewUrl = useRef<string | null>(null)
  const [preview, setPreview] = useState<{ url: string; name: string } | null>(null)
  useEffect(() => () => { if (previewUrl.current) URL.revokeObjectURL(previewUrl.current) }, [target, recipe, run.id])
  function close() { if (previewUrl.current) URL.revokeObjectURL(previewUrl.current); previewUrl.current = null; setPreview(null) }
  async function open(output: RecipeTestOutput, show: boolean, signal: AbortSignal) {
    const blob = await downloadRecipeTestOutput(target, recipe, run.id, output, signal)
    if (signal.aborted) return
    const url = URL.createObjectURL(blob)
    if (show) { if (previewUrl.current) URL.revokeObjectURL(previewUrl.current); previewUrl.current = url; setPreview({ url, name: output.fileName }) }
    else {
      const anchor = document.createElement('a'); anchor.href = url; anchor.download = output.fileName
      document.body.append(anchor); anchor.click(); anchor.remove()
      setTimeout(() => URL.revokeObjectURL(url), 30000)
    }
  }
  if (!run.outputs?.length) return null
  return <Stack spacing={1}>
    <Alert severity="info">Test outputs are for validation only. Download them to your Downloads folder. They are not recorded as organization Artifact evidence.</Alert>
    {run.outputs.map(output => <Box key={output.id} sx={{ border: 1, borderColor: 'divider', borderRadius: 1, p: 1.5 }}>
      <Stack spacing={1}>
        <Typography sx={{ fontWeight: 650, overflowWrap: 'anywhere' }}>{output.fileName}</Typography>
        <Typography variant="body2" color="text.secondary">Step {output.nodeId} · {(output.bytes / 1024).toFixed(1)} KB · Captured {new Date(output.capturedAtUtc).toLocaleString()}</Typography>
        <Stack direction="row" spacing={1}>
          {['image/png', 'image/jpeg'].includes(output.contentType) && <Button disabled={mutation.busy} onClick={() => void mutation.run(signal => open(output, true, signal))}>Preview test output</Button>}
          <Button variant="outlined" disabled={mutation.busy} onClick={() => void mutation.run(signal => open(output, false, signal))}>Download test output</Button>
        </Stack>
      </Stack>
    </Box>)}
    {mutation.message && <Alert severity="error">{mutation.message}</Alert>}
    <Dialog open={Boolean(preview)} onClose={close} fullWidth maxWidth="xl">
      <DialogTitle>{preview?.name}</DialogTitle>
      <DialogContent><Typography variant="body2" sx={{ mb: 2 }}>Test output for validation. Organization Artifact evidence is unchanged.</Typography>
        {preview && <Box component="img" src={preview.url} alt={'Test capture: ' + preview.name} sx={{ display: 'block', maxWidth: '100%', height: 'auto', mx: 'auto' }} />}
      </DialogContent>
      <DialogActions><Button onClick={close}>Close preview</Button></DialogActions>
    </Dialog>
  </Stack>
}