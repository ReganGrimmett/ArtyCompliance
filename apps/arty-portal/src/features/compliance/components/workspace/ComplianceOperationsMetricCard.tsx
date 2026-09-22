import type { ReactNode } from 'react'
import { Box, Card, CardActionArea, Stack, Typography } from '@mui/material'
import { useNavigate } from 'react-router-dom'
import SettingHelp, { type SettingHelpMetadata } from '../../../../components/settings/SettingHelp'

export default function ComplianceOperationsMetricCard({
  label, value, path, help, children,
}: { label: string; value: number | null; path: string | null; help: SettingHelpMetadata; children?: ReactNode }) {
  const navigate = useNavigate()
  const available = value !== null && path !== null
  return (
    <Card variant="outlined" sx={{ minWidth: 0, height: '100%' }}>
      <Stack direction="row" spacing={1} sx={{ alignItems: 'center', justifyContent: 'space-between', pl: 2, pr: 1 }}>
        <Typography component="h3" variant="subtitle1" sx={{ fontWeight: 700 }}>{label}</Typography>
        <SettingHelp metadata={help} />
      </Stack>
      <CardActionArea disabled={!available} aria-label={available ? `Open ${label} inventory` : `${label} unavailable`}
        onClick={() => { if (path) navigate(path) }} sx={{ px: 2, py: 1.5, minHeight: 88 }}>
        <Typography component="p" sx={{ m: 0, fontSize: { xs: '2.4rem', xl: '3rem' }, fontWeight: 800, lineHeight: 1.15 }}>
          {value === null ? <Box component="span" sx={{ fontSize: '1.1rem' }}>Restricted</Box> : value.toLocaleString()}
        </Typography>
      </CardActionArea>
      {children && <Box sx={{ px: 1, pb: 1.5 }}>{children}</Box>}
    </Card>
  )
}
