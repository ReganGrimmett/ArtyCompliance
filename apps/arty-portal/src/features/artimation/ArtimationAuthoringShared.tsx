import { Alert, Button, CircularProgress, Stack } from '@mui/material'
export function AuthoringReadState({ loading, error, reload }: { loading: boolean; error: boolean; reload: () => void }) {
  if (loading) return <Stack direction="row" role="status" sx={{ gap: 2, alignItems: 'center' }}><CircularProgress size={24} />Loading current workspace data</Stack>
  if (error) return <Alert severity="error" action={<Button color="inherit" onClick={reload}>Retry</Button>}>The current workspace data could not be verified.</Alert>
  return null
}
