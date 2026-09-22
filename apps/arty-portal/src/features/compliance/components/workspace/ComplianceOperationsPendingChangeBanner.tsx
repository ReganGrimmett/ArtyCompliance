import { useEffect, useId, useState } from 'react'
import { Alert, Box, Collapse, Stack, Typography } from '@mui/material'
import { useLocation, useNavigate } from 'react-router-dom'
import ArtyActionButton from '../../../../components/actions/ArtyActionButton'
import { useComplianceWorkspace } from '../../context/ComplianceOperationsWorkspaceContext'
import { useComplianceOperationsRead } from '../../hooks/useComplianceOperationsRead'
import { canComplianceOperation, type ComplianceRequestScope } from '../../security/complianceOperationsAccess'
import { complianceOperationsPermissions as P } from '../../security/complianceOperationsPermissions'
import {
  getCompliancePendingChangeAttention, type CompliancePendingChangeAttentionResult,
} from '../../../../services/api/complianceOperationsWorkspaceRuntime'
import {
  pendingChangeReviewPath, pendingChangePreferenceKey,
  parsePendingChangeCollapsedPreference, showPendingChangeBanner,
} from '../../models/complianceOperationsAttentionModel'
import { complianceBannerLocation, complianceDateLabel } from '../../models/complianceOperationsWorkspaceGuiModel'

function PendingBanner({
  result, scope,
}: { result: CompliancePendingChangeAttentionResult; scope: ComplianceRequestScope }) {
  const navigate = useNavigate()
  const contentId = useId()
  const storageKey = pendingChangePreferenceKey(result.userId, scope)
  const [collapsed, setCollapsed] = useState(() => {
    try { return parsePendingChangeCollapsedPreference(window.localStorage.getItem(storageKey)) }
    catch { return false }
  })
  useEffect(() => {
    const onStorage = (event: StorageEvent) => {
      if (event.key === storageKey || event.key === null)
        setCollapsed(parsePendingChangeCollapsedPreference(event.newValue))
    }
    window.addEventListener('storage', onStorage)
    return () => window.removeEventListener('storage', onStorage)
  }, [storageKey])
  const toggle = () => {
    const next = !collapsed
    setCollapsed(next)
    try { window.localStorage.setItem(storageKey, JSON.stringify({ version: 1, collapsed: next })) }
    catch { /* Presentation remains usable when preference storage is unavailable. */ }
  }
  return (
    <Alert severity="warning" variant="outlined" icon={false}
      data-testid="pending-change-banner" sx={{ width: '100%', minWidth: 0 }}>
      <Stack spacing={1}>
        <Stack direction="row" spacing={1.5} useFlexGap
          sx={{ alignItems: 'center', flexWrap: 'wrap', justifyContent: 'space-between' }}>
          <Typography component="p" role="status" aria-live="polite" aria-atomic="true"
            sx={{ m: 0, fontWeight: 750, fontSize: '1rem' }}>
            {result.attention.pendingCount.toLocaleString()} changes requiring review
          </Typography>
          <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
            <ArtyActionButton intent="navigate" onClick={() => navigate(pendingChangeReviewPath())}>
              Review changes
            </ArtyActionButton>
            <ArtyActionButton intent="neutral" onClick={toggle}
              aria-expanded={!collapsed} aria-controls={contentId}>
              {collapsed ? 'Expand details' : 'Collapse details'}
            </ArtyActionButton>
          </Stack>
        </Stack>
        <Collapse in={!collapsed}>
          <Box id={contentId}>
            <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap', mb: 1 }}>
              {result.attention.categories.map(category => (
                <ArtyActionButton key={category.categoryKey} intent="navigate" variant="text"
                  aria-label={`Review ${category.displayName}: ${category.pendingCount} pending`}
                  onClick={() => navigate(pendingChangeReviewPath(category.categoryKey))}>
                  {category.displayName}: {category.pendingCount.toLocaleString()}
                </ArtyActionButton>
              ))}
            </Stack>
            <Typography variant="body2" color="text.secondary">
              Oldest pending change: {complianceDateLabel(result.attention.oldestPendingAtUtc)}
            </Typography>
          </Box>
        </Collapse>
      </Stack>
    </Alert>
  )
}

export default function ComplianceOperationsPendingChangeBanner() {
  const runtime = useComplianceWorkspace()
  const location = useLocation()
  const enabled = Boolean(runtime.scope && canComplianceOperation(runtime.access, runtime.scope, P.changeReviewsView))
  const query = useComplianceOperationsRead(runtime.readScope, runtime.stamp,
    getCompliancePendingChangeAttention, enabled, `${runtime.refreshVersion}:${location.key}`)
  if (!enabled || !runtime.scope) return null
  if (query.error) return <Alert severity="warning" role="status">
    Pending changes could not be verified. Use Refresh status to try again.
  </Alert>
  const result = query.data
  if (!result || !showPendingChangeBanner(result.attention.bannerScope,
    complianceBannerLocation(location.pathname), result.attention.pendingCount)) return null

  const preferenceKey = pendingChangePreferenceKey(result.userId, runtime.scope)
  return <PendingBanner key={preferenceKey} result={result} scope={runtime.scope} />
}
