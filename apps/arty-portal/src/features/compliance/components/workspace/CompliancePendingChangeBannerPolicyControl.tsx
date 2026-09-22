import { Alert, MenuItem, Stack, TextField, Typography } from '@mui/material'
import SettingHelp from '../../../../components/settings/SettingHelp'
import type { PendingChangeBannerScope } from '../../../../services/api/complianceOperationsWorkspaceRuntime'

const metadata = {
  name: 'Pending change banner location',
  description: 'Choose where authorized users see unresolved inventory Change Reviews.',
  controls: 'Workspace-wide or Overview-only banner placement.',
  scope: 'The current target organization. This is the same Alert Rules configuration in local and main Settings.',
  expectedBehavior: 'The banner is expanded by default. A user may collapse it to a persistent ribbon without changing this administrator policy.',
  example: 'Choose all Compliance Operations pages to retain review attention while navigating inventory details.',
  defaultBehavior: 'All Compliance Operations pages.',
  consequence: 'This setting does not grant review permissions, change notification recipients, or dismiss pending changes.',
}
export default function CompliancePendingChangeBannerPolicyControl({
  value, disabled, onChange,
}: { value: unknown; disabled: boolean; onChange: (value: PendingChangeBannerScope) => void }) {
  const current = value === undefined ? 'Workspace' : value
  const valid = current === 'Workspace' || current === 'OverviewOnly'
  return (
    <Stack spacing={1.5}>
      <Stack direction="row" spacing={1} sx={{ alignItems: 'center', justifyContent: 'space-between' }}>
        <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>Persistent change alert</Typography>
        <SettingHelp metadata={metadata} />
      </Stack>
      {!valid && <Alert severity="warning">The saved banner location is not supported. Select a valid policy before saving.</Alert>}
      <TextField select fullWidth label="Pending change banner location"
        value={valid ? current : ''} disabled={disabled}
        onChange={event => {
          const next = event.target.value
          if (next === 'Workspace' || next === 'OverviewOnly') onChange(next)
        }}
        helperText="Saved in Alert Rules. Individual collapse preferences remain separate.">
        <MenuItem value="Workspace">All Compliance Operations pages</MenuItem>
        <MenuItem value="OverviewOnly">Overview only</MenuItem>
      </TextField>
    </Stack>
  )
}
