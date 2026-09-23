import { Alert, Box, Button, Paper, Skeleton, Stack, Typography } from '@mui/material'
import { useNavigate } from 'react-router-dom'
import ArtyActionButton from '../../../../components/actions/ArtyActionButton'
import type { SettingHelpMetadata } from '../../../../components/settings/SettingHelp'
import {
  getComplianceOperationsOverview, type ComplianceOperationsOverviewResponse,
} from '../../../../services/api/complianceOperationsOverview'
import { useComplianceWorkspace } from '../../context/ComplianceOperationsWorkspaceContext'
import { useComplianceOperationsRead } from '../../hooks/useComplianceOperationsRead'
import { canComplianceOperation } from '../../security/complianceOperationsAccess'
import { complianceOperationsPermissions as P } from '../../security/complianceOperationsPermissions'
import { pendingChangeReviewPath } from '../../models/complianceOperationsAttentionModel'
import { complianceDateLabel, complianceInventoryMetricPath, complianceWorkspaceNavigation } from '../../models/complianceOperationsWorkspaceGuiModel'
import type { ComplianceInventoryArea } from '../../models/complianceOperationsInventoryWorkspaceModel'
import ComplianceOperationsMetricCard from './ComplianceOperationsMetricCard'
import ComplianceOperationsSourceHealthPanel from './ComplianceOperationsSourceHealthPanel'

const inventoryScope = 'Authorized persisted inventory in the active target organization; this is separate from Admin Users.'
const help = (name: string, description: string, example: string): SettingHelpMetadata => ({
  name, description, controls: 'Navigation to the corresponding canonical inventory view.',
  scope: inventoryScope, expectedBehavior: 'Counts come from persisted authorized records. Restricted counts are never presented as zero.',
  example,
})
const metrics = [
  { key: 'totalUsers', label: 'Users', area: 'users', permission: P.usersView, category: 'Users',
    help: help('Users', 'Canonical directory inventory users visible to the current actor. This does not count application login assignments.', 'Open Users to inspect directory inventory.') },
  { key: 'distinctPrivilegedUsers', label: 'Privileged Users', area: 'privileged-access', permission: P.privilegedAccessView, category: 'PrivilegedAccess',
    help: help('Privileged Users', 'Distinct users represented by privileged assignments, not the number of assignments.', 'Open Privileged Access to inspect the assignments behind this total.') },
  { key: 'totalDevices', label: 'Devices', area: 'devices', permission: P.devicesView, category: 'Devices',
    help: help('Devices', 'Canonical devices after source reconciliation. Multiple source observations do not intentionally create one device per source.', 'Choose an operating system to open the matching device filter.') },
  { key: 'totalSoftwareProducts', label: 'Software', area: 'software', permission: P.softwareView, category: 'Software',
    help: help('Software', 'Canonical discovered software products. This is not a count of installations or vulnerabilities.', 'Choose Review Required to open the software governance filter.') },
  { key: 'confirmedServiceAccounts', label: 'Service Accounts', area: 'service-accounts', permission: P.serviceAccountsView, category: 'ServiceAccounts',
    help: help('Service Accounts', 'Confirmed service accounts in the canonical inventory. Candidates are shown separately and are not automatically confirmed.', 'Choose Candidates to open the candidate detection view.') },
] as const

function softwareReviewCount(overview: ComplianceOperationsOverviewResponse): number | null {
  const value = overview.inventory.software
  if (!value || typeof value !== 'object' || !('reviewRequiredProducts' in value)) return null
  const count = value.reviewRequiredProducts
  return typeof count === 'number' && Number.isSafeInteger(count) && count >= 0 ? count : null
}

export default function ComplianceOperationsWorkspacePage() {
  const runtime = useComplianceWorkspace()
  const navigate = useNavigate()
  const can = (permission: string) => Boolean(runtime.scope && canComplianceOperation(runtime.access, runtime.scope, permission))
  const allowed = can(P.inventoryViewOverview)
  const query = useComplianceOperationsRead(runtime.readScope, runtime.stamp,
    getComplianceOperationsOverview, allowed, runtime.refreshVersion)
  const overview = query.data
  const softwareReviews = overview ? softwareReviewCount(overview) : null
  const navigationEntries = complianceWorkspaceNavigation(runtime.access, runtime.scope)
  return (
    <Box component="section" aria-label="Compliance Operations overview" aria-busy={query.loading} sx={{ width: '100%', minWidth: 0 }}>
      <Stack spacing={3}>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5} sx={{ justifyContent: 'space-between', alignItems: { sm: 'center' } }}>
          <Box>
            <Typography variant="h4" component="h1" sx={{ fontWeight: 800 }}>Compliance Operations</Typography>
            <Typography color="text.secondary" sx={{ mt: 0.5 }}>{runtime.access?.targetName ?? 'Active workspace'}</Typography>
          </Box>
        </Stack>
        <Paper
          component="nav"
          variant="outlined"
          aria-label="Compliance Operations primary navigation"
          sx={{
            px: 1,
            py: 1,
            bgcolor: 'background.paper',
            overflowX: 'auto',
          }}
        >
          <Stack
            direction="row"
            spacing={0.5}
            sx={{
              minWidth: 'max-content',
            }}
          >
            {navigationEntries.map(entry => (
              <Button
                key={entry.key}
                variant={
                  entry.key === 'overview'
                    ? 'contained'
                    : 'text'
                }
                disabled={!entry.enabled}
                title={
                  entry.enabled
                    ? undefined
                    : entry.unavailableReason
                }
                aria-current={
                  entry.key === 'overview'
                    ? 'page'
                    : undefined
                }
                onClick={() =>
                  navigate(
                    entry.path,
                  )
                }
                sx={{
                  minHeight: 40,
                  whiteSpace: 'nowrap',
                }}
              >
                {entry.label}
              </Button>
            ))}
          </Stack>
        </Paper>
        {!allowed && !runtime.loading && <Alert severity="info">Inventory overview access is not available for the current workspace.</Alert>}
        {query.error && <Alert severity="error">{query.error}</Alert>}
        {query.loading && !overview && allowed && <Skeleton variant="rounded" height={190} />}
        {overview && <>
          <Box sx={{ display: 'grid', gridTemplateColumns: {
            xs: 'minmax(0, 1fr)', sm: 'repeat(2, minmax(0, 1fr))',
            lg: 'repeat(3, minmax(0, 1fr))', xl: 'repeat(5, minmax(0, 1fr))',
          }, gap: 2 }}>
            {metrics.map(metric => {
              const visible = can(metric.permission)
              const value = visible ? overview.assets[metric.key] : null
              const pending = can(P.changeReviewsView)
                ? overview.changeReviewAlert?.categories.find(item => item.categoryKey === metric.category)?.pendingCount
                : undefined
              const go = (filters: Readonly<Record<string, string>> = {}) =>
                navigate(complianceInventoryMetricPath(metric.area as ComplianceInventoryArea, filters))
              return (
                <ComplianceOperationsMetricCard key={metric.key} label={metric.label} value={value}
                  path={visible ? complianceInventoryMetricPath(metric.area,
                    metric.area === 'service-accounts' ? { detectionStatuses: 'Confirmed' } : {}) : null} help={metric.help}>
                  {visible && <Stack spacing={0.5} sx={{ alignItems: 'flex-start' }}>
                    {typeof pending === 'number' && pending > 0 &&
                      <ArtyActionButton intent="navigate" variant="text" onClick={() => navigate(pendingChangeReviewPath(metric.category))}>
                        Pending Review: {pending.toLocaleString()}
                      </ArtyActionButton>}
                    {metric.area === 'devices' && overview.assets.operatingSystems?.map(os =>
                      <ArtyActionButton key={os.operatingSystem} intent="navigate" variant="text"
                        onClick={() => go({ operatingSystems: os.operatingSystem })}>
                        {os.operatingSystem}: {os.deviceCount.toLocaleString()}
                      </ArtyActionButton>)}
                    {metric.area === 'software' && softwareReviews !== null &&
                      <ArtyActionButton intent="navigate" variant="text" onClick={() => go({ governanceStatuses: 'ReviewRequired' })}>
                        Review Required: {softwareReviews.toLocaleString()}
                      </ArtyActionButton>}
                    {metric.area === 'service-accounts' && overview.assets.candidateServiceAccounts !== null &&
                      <ArtyActionButton intent="navigate" variant="text" onClick={() => go({ detectionStatuses: 'Candidate' })}>
                        Candidates: {overview.assets.candidateServiceAccounts.toLocaleString()}
                      </ArtyActionButton>}
                  </Stack>}
                </ComplianceOperationsMetricCard>
              )
            })}
          </Box>
          <Typography variant="body2" color="text.secondary">
            Current As Of: {complianceDateLabel(overview.currentAsOfUtc)}
          </Typography>
          {(overview.findings || overview.poam) && <Paper variant="outlined" sx={{ p: 2.5 }}>
            <Stack spacing={1.5}>
              <Typography variant="h6" component="h2" sx={{ fontWeight: 750 }}>Findings / POA&amp;M</Typography>
              {overview.findings && <Stack direction="row" spacing={2} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
                <Typography>Active findings: {overview.findings.activeCount.toLocaleString()}</Typography>
                <Typography>Closed: {overview.findings.closedCount.toLocaleString()}</Typography>
                <ArtyActionButton intent="open" onClick={() => navigate('/findings')}>Open Findings</ArtyActionButton>
              </Stack>}
              {overview.poam && <Stack direction="row" spacing={2} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
                <Typography>Active plans: {overview.poam.activePlanCount.toLocaleString()}</Typography>
                <Typography>Active items: {overview.poam.activeItemCount.toLocaleString()}</Typography>
                <Typography>Overdue items: {overview.poam.overdueItemCount.toLocaleString()}</Typography>
                <ArtyActionButton intent="open" onClick={() => navigate('/poam')}>Open POA&amp;M</ArtyActionButton>
              </Stack>}
            </Stack>
          </Paper>}
          {overview.vulnerability && <Paper variant="outlined" sx={{ p: 2.5 }}>
            <Typography variant="h6" component="h2" sx={{ fontWeight: 750, mb: 1 }}>Vulnerability Management</Typography>
            <Alert severity="info">{overview.vulnerability.message}</Alert>
          </Paper>}
        </>}
        <ComplianceOperationsSourceHealthPanel />
      </Stack>
    </Box>
  )
}
