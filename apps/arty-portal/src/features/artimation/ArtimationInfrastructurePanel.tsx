import { useEffect, useRef, useState } from 'react'
import { Alert, Button, Card, CardContent, Checkbox, Chip, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, Stack, Typography } from '@mui/material'
import { useArtySession } from '../../auth/ArtySessionContext'
import { artyPermissions as P, hasAllPermissions } from '../../auth/permissions'
import { deployInfrastructure, latestInfrastructure, planInfrastructure, readInfrastructureIdentityInventory, testInfrastructure, planRunnerRelease, updateRunnerRelease, type RunnerReleasePlan, type InfrastructureIntent, type InfrastructurePlan, type InfrastructureDeployment, type InfrastructureIdentityInventory } from '../../services/api/artimationInfrastructure'
import { artimationSessionStamp, canAuthorArtimation } from './artimationWorkspaceModel'
export default function ArtimationInfrastructurePanel({ onChanged }: { onChanged?: () => void }) {
  const session = useArtySession(); const stamp = artimationSessionStamp(session)
  if (!stamp || !canAuthorArtimation(session.context, P.artimationRunnerAdmin) || !session.context?.permissions.includes(P.deploymentView)) return null
  return <Infrastructure key={stamp} target={session.context.targetOrganizationId} permissions={session.context.permissions} onChanged={onChanged} />
}
function Infrastructure({ target, permissions, onChanged }: { target: string; permissions: string[]; onChanged?: () => void }) {
  const [intent, setIntent] = useState<InfrastructureIntent>({ browser: true, powerShell: false, evidenceStorage: true })
  const [plan, setPlan] = useState<InfrastructurePlan | null>(null); const [deployment, setDeployment] = useState<InfrastructureDeployment | null>(null)
  const [identities, setIdentities] = useState<InfrastructureIdentityInventory | null>(null); const [identityError, setIdentityError] = useState(false)
  const [releasePlan, setReleasePlan] = useState<RunnerReleasePlan | null>(null); const [releaseReview, setReleaseReview] = useState(false); const [releaseNeedsTest, setReleaseNeedsTest] = useState(false)
  const [busy, setBusy] = useState(''); const [error, setError] = useState(''); const [review, setReview] = useState(false)
  const active = useRef(true); const operation = useRef<AbortController | null>(null)
  useEffect(() => {
    active.current = true
    const controller = new AbortController()
    void latestInfrastructure(target, controller.signal).then(data => { if (active.current && !controller.signal.aborted) setDeployment(data) }).catch(() => { if (active.current && !controller.signal.aborted) setError('The persisted deployment status is unavailable. Refresh readiness before deploying.') })
    void readInfrastructureIdentityInventory(target, controller.signal).then(data => { if (active.current && !controller.signal.aborted) { setIdentities(data); setIdentityError(false) } }).catch(() => { if (active.current && !controller.signal.aborted) setIdentityError(true) })
    return () => { active.current = false; controller.abort(); operation.current?.abort() }
  }, [target])
  const canDeploy = hasAllPermissions(permissions, [P.deploymentManage, ...(intent.evidenceStorage ? [P.storageManage] : [])])
  const run = async (name: string, action: (signal: AbortSignal) => Promise<void>) => {
    if (operation.current || !active.current) return
    const controller = new AbortController(); operation.current = controller; setBusy(name); setError('')
    try { await action(controller.signal) } catch { if (active.current && !controller.signal.aborted) setError(name === 'Testing configuration' ? 'Configuration verification did not pass. An authenticated runner heartbeat and verified storage are required. Review runner status and try the configuration test again.' : 'The operation did not establish a successful result. Refresh persisted status and readiness before retrying; partial provisioning is preserved.') }
    finally { if (active.current && !controller.signal.aborted) { setBusy(''); operation.current = null } }
  }
  const check = () => run('Checking readiness', async signal => {
    const result = await planInfrastructure(target, intent, signal)
    const [status, identityInventory] = await Promise.all([latestInfrastructure(target, signal), readInfrastructureIdentityInventory(target, signal)])
    if (active.current && !signal.aborted) { setPlan(result); setDeployment(status); setIdentities(identityInventory); setIdentityError(false) }
  })
  const change = (key: keyof InfrastructureIntent, value: boolean) => { setIntent(previous => ({ ...previous, [key]: value })); setPlan(null); setReview(false) }
  const test = () => deployment && run('Testing configuration', async signal => {
    const result = await testInfrastructure(target, deployment.deploymentId, signal)
    if (active.current && !signal.aborted) { setDeployment(result); setReleaseNeedsTest(false); onChanged?.() }
  })
  const canUpdate = permissions.includes(P.deploymentManage)
  const checkRelease = (type: RunnerReleasePlan['runnerType']) => deployment && run('Checking approved runner release', async signal => {
    setReleasePlan(null)
    const result = await planRunnerRelease(target, deployment.deploymentId, type, signal)
    if (active.current && !signal.aborted) setReleasePlan(result)
  })
  const updateRelease = () => releasePlan && run('Updating reviewed idle runner fleet', async signal => {
    setReleaseReview(false)
    const result = await updateRunnerRelease(target, releasePlan, signal)
    if (active.current && !signal.aborted) { setDeployment(result); setReleasePlan(null); setReleaseNeedsTest(true); onChanged?.() }
  })
  const deploy = () => run('Deploying approved infrastructure', async signal => {
    setReview(false)
    const result = await deployInfrastructure(target, intent, signal)
    if (active.current && !signal.aborted) { setDeployment(result); setPlan(null); onChanged?.() }
  })
  return <Card variant="outlined" sx={{ '& .MuiButton-outlined:not(.Mui-disabled)': { color: theme => theme.palette.mode === 'dark' ? theme.palette.primary.light : theme.palette.primary.dark } }}><CardContent><Stack spacing={2}>
    <Typography variant="h6">Deploy Artimation infrastructure</Typography>
    <Typography color="text.secondary">Prepare the current organization for governed collection. The server derives its approved directory, identities, release packages and evidence namespace. Existing Microsoft collector connections remain unchanged.</Typography>
    <Stack spacing={1}>
      <Typography variant="subtitle1">Microsoft application roles</Typography>
      {identityError && <Alert severity="warning">ARTY could not verify the saved Microsoft application roles. Check readiness again before deployment.</Alert>}
      {identities && <Alert severity={identities.hasCollision ? 'error' : 'info'}><Typography>{identities.summary}</Typography>
        {identities.items.map(item => <Typography key={item.kind + ':' + item.servicePrincipalObjectId} variant="body2">{item.name} · {item.kind === 'CollectorConnection' ? 'Microsoft collector Connection' : 'Artimation runner workload'} · {item.status}</Typography>)}
      </Alert>}
    </Stack>
    <Stack direction={{ xs: 'column', md: 'row' }} spacing={1}>
      <FormControlLabel control={<Checkbox checked={intent.browser} disabled={Boolean(busy)} onChange={event => change('browser', event.target.checked)} />} label="Browser Runner" />
      <FormControlLabel control={<Checkbox checked={intent.powerShell} disabled={Boolean(busy)} onChange={event => change('powerShell', event.target.checked)} />} label="PowerShell Runner" />
      <FormControlLabel control={<Checkbox checked={intent.evidenceStorage} disabled={Boolean(busy)} onChange={event => change('evidenceStorage', event.target.checked)} />} label="ARTY-managed evidence storage" />
    </Stack>
    <Typography variant="body2">Browser collection automatically includes an active Browser Runner and a warm standby so another collection can start while one run is occupied. Governed Scripts use a PowerShell Runner. Evidence storage keeps verified outputs outside the database and preserves historical evidence versions.</Typography>
    {error && <Alert severity="error">{error}</Alert>}
    {busy && <Alert severity="info" role="status">{busy}. Keep this organization selected while the operation runs.</Alert>}
    {plan && <><Typography variant="subtitle1">Deployment profile: {plan.profile}</Typography>{plan.requirements.map(item => <Stack key={item.name} spacing={0.5}><Stack direction="row" spacing={1} sx={{ alignItems: 'center' }}><Typography sx={{ fontWeight: 600 }}>{item.name}</Typography><Chip size="small" label={item.state} color={item.state === 'READY' ? 'success' : item.state === 'BLOCKED' ? 'error' : 'warning'} /></Stack><Typography variant="body2">{item.detail}</Typography></Stack>)}</>}
    {deployment && <Alert severity={deployment.state === 'Active' && !deployment.requiresConfigurationVerification ? 'success' : deployment.state === 'Failed' ? 'error' : 'info'}>
      <Typography sx={{ fontWeight: 600 }}>Persisted deployment: {deployment.state === 'Active' ? deployment.requiresConfigurationVerification ? 'Runner verification required' : 'Configuration verified' : deployment.state}</Typography>
      <Typography variant="body2">Updated {new Date(deployment.updatedAtUtc).toLocaleString()}. {deployment.state === 'Initializing' ? 'Infrastructure is provisioned; run Test configuration to verify actual authenticated heartbeats and storage.' : ''}</Typography>
      {deployment.failureCode && <Typography variant="body2">{deployment.failureCode}</Typography>}
    </Alert>}
    {!canDeploy && <Alert severity="info">Deployment management{intent.evidenceStorage ? ' and Storage management' : ''} permissions are required to provision the selected capabilities.</Alert>}
    <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
      <Button variant="outlined" disabled={Boolean(busy) || !Object.values(intent).some(Boolean)} onClick={() => void check()}>Check readiness</Button>
      <Button variant="contained" disabled={Boolean(busy) || !plan?.canDeploy || !canDeploy} onClick={() => setReview(true)}>Review deployment</Button>
      <Button variant="outlined" disabled={Boolean(busy) || !canDeploy || !deployment || !['Initializing', 'Active'].includes(deployment.state)} onClick={() => void test()}>Test configuration</Button>
    </Stack>
    {deployment?.state === 'Active' && <Stack spacing={1}>
      <Typography variant="subtitle1">Update existing runners</Typography>
      <Typography variant="body2" color="text.secondary">Review one approved release for every stopped, idle runner of the selected type. Existing identities and history are preserved. Operating runners, unresolved selectors and unreleased capacity leases block the fleet update.</Typography>
      {(releaseNeedsTest || deployment.requiresConfigurationVerification) && <Alert severity="info">The runner release was installed. Run Test configuration to verify its fresh authenticated heartbeat; installation is not a verified health result.</Alert>}
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
        <Button variant="outlined" disabled={Boolean(busy)} onClick={() => void checkRelease('Web')}>Check Browser runner release</Button>
        <Button variant="outlined" disabled={Boolean(busy)} onClick={() => void checkRelease('Windows')}>Check PowerShell runner release</Button>
      </Stack>
      {releasePlan && <><Typography sx={{ overflowWrap: 'anywhere' }}>{releasePlan.runnerType === 'Web' ? 'Browser' : 'PowerShell'} runners: {releasePlan.runnerCount} · {releasePlan.currentVersion} → {releasePlan.releaseVersion}</Typography>
        {releasePlan.requirements.map(item => <Alert key={item.name} severity={item.state === 'BLOCKED' ? 'warning' : item.state === 'READY' ? 'success' : 'info'}><strong>{item.name}</strong>: {item.detail}</Alert>)}
        <Button variant="contained" disabled={Boolean(busy) || !canUpdate || !releasePlan.canUpdate} onClick={() => setReleaseReview(true)}>Review runner update</Button></>}
    </Stack>}
    <Dialog open={releaseReview} onClose={() => setReleaseReview(false)} fullWidth maxWidth="sm" aria-labelledby="runner-release-review-title">
      <DialogTitle id="runner-release-review-title">Review approved runner fleet update</DialogTitle>
      <DialogContent><Stack spacing={2}><Typography>Update all {releasePlan?.runnerCount} existing {releasePlan?.runnerType === 'Web' ? 'Browser' : 'PowerShell'} runner{releasePlan?.runnerCount === 1 ? '' : 's'} for this organization to the server-approved release.</Typography><Typography>The server rechecks the reviewed package, target authority, every exclusive idle state and capacity lease before changing the fleet. Existing workload identities, certificates, target scope and historical receipts remain intact. Unresolved work is never reset or discarded.</Typography><Typography>No new cloud identity or application-role grant is created. Test configuration must verify fresh authenticated heartbeats from every runner after installation.</Typography></Stack></DialogContent>
      <DialogActions><Button onClick={() => setReleaseReview(false)}>Cancel</Button><Button variant="contained" disabled={Boolean(busy) || !canUpdate || !releasePlan?.canUpdate} onClick={() => void updateRelease()}>Update idle runners</Button></DialogActions>
    </Dialog>
    <Dialog open={review} onClose={() => setReview(false)} fullWidth maxWidth="sm" aria-labelledby="infrastructure-review-title">
      <DialogTitle id="infrastructure-review-title">Review Artimation deployment</DialogTitle><DialogContent><Stack spacing={2}><Typography>Deploy the selected capabilities using {plan?.profile} for the current organization.</Typography><Typography>This provisions nonexportable certificate workload identities and the ARTY runner application role, enrolls the approved runners, and initializes selected ARTY-managed storage. Browser collection includes warm standby capacity automatically. It does not grant Microsoft data-collection permissions or change the existing collector application.</Typography><Typography>Production and unsupported host profiles require their separately approved deployment procedure. Configuration verification remains a separate real acceptance gate.</Typography></Stack></DialogContent>
      <DialogActions><Button onClick={() => setReview(false)}>Cancel</Button><Button variant="contained" disabled={!canDeploy || !plan?.canDeploy || Boolean(busy)} onClick={() => void deploy()}>Deploy infrastructure</Button></DialogActions>
    </Dialog>
  </Stack></CardContent></Card>
}
