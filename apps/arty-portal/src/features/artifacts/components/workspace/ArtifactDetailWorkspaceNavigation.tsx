import { Paper, Tab, Tabs } from '@mui/material'
import DashboardRoundedIcon from '@mui/icons-material/DashboardRounded'
import AccountTreeOutlinedIcon from '@mui/icons-material/AccountTreeOutlined'
import FactCheckOutlinedIcon from '@mui/icons-material/FactCheckOutlined'
import DescriptionOutlinedIcon from '@mui/icons-material/DescriptionOutlined'
import VerifiedOutlinedIcon from '@mui/icons-material/VerifiedOutlined'
import SettingsRoundedIcon from '@mui/icons-material/SettingsRounded'
import HistoryRoundedIcon from '@mui/icons-material/HistoryRounded'
import type { ArtifactWorkspaceTab } from '../../models/artifactWorkspaceRouteModel'

type Props = { activeTab: ArtifactWorkspaceTab; tabs: readonly ArtifactWorkspaceTab[]; getTabLabel: (tab: ArtifactWorkspaceTab) => string; onTabChange: (tab: ArtifactWorkspaceTab) => void }
const icons = { overview: DashboardRoundedIcon, 'control-mappings': AccountTreeOutlinedIcon, 'assessments-using': FactCheckOutlinedIcon, details: DescriptionOutlinedIcon, versions: VerifiedOutlinedIcon, automation: SettingsRoundedIcon, history: HistoryRoundedIcon }
export default function ArtifactDetailWorkspaceNavigation(props: Props) {
  return <Paper component="nav" aria-label="Artifact workspace sections" data-testid="artifact-detail-workspace-navigation" variant="outlined" sx={{ borderRadius: '24px', overflow: 'hidden', p: .25 }}>
    <Tabs value={props.activeTab} onChange={(_, value: ArtifactWorkspaceTab) => props.onTabChange(value)} aria-label="Artifact workspace navigation" variant="scrollable" scrollButtons="auto" allowScrollButtonsMobile sx={{ minHeight: 36, '& .MuiTabs-indicator': { display: 'none' }, '& .MuiTabs-flexContainer': { gap: .25 }, '& .MuiTab-root': { minHeight: 36, minWidth: 'auto', px: { xs: 1.5, md: 2 }, py: .75, textTransform: 'none', fontSize: '.875rem', fontWeight: 700, whiteSpace: 'nowrap', borderRadius: '22px', color: 'primary.main' }, '& .MuiTab-root.Mui-selected': { bgcolor: 'primary.main', color: 'primary.contrastText' }, '& .MuiTab-root.Mui-focusVisible': { outline: '2px solid', outlineColor: 'primary.main', outlineOffset: '-2px' } }}>
      {props.tabs.map(tab => { const Icon = icons[tab]; return <Tab key={tab} value={tab} icon={<Icon sx={{ fontSize: 18 }} />} iconPosition="start" aria-current={props.activeTab === tab ? 'page' : undefined} label={props.getTabLabel(tab)} aria-label={props.getTabLabel(tab)} /> })}
    </Tabs>
  </Paper>
}