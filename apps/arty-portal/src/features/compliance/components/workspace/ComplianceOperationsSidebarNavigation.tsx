import { ArtySessionContext } from '../../../../auth/ArtySessionContext'
import { canEnterArtimation, artimationRoot } from '../../../artimation/artimationWorkspaceModel'
import { useState, useContext } from 'react'
import {
  Box, Collapse, List, ListItemButton, ListItemIcon, ListItemText, Menu, MenuItem, Tooltip, Typography,
} from '@mui/material'
import VerifiedUserRoundedIcon from '@mui/icons-material/VerifiedUserRounded'
import ExpandLessRoundedIcon from '@mui/icons-material/ExpandLessRounded'
import ExpandMoreRoundedIcon from '@mui/icons-material/ExpandMoreRounded'
import { useLocation, useNavigate } from 'react-router-dom'
import { useComplianceWorkspace } from '../../context/ComplianceOperationsWorkspaceContext'
import {
  complianceWorkspaceNavigation, complianceNavigationSelected, isComplianceOperationsLocation,
} from '../../models/complianceOperationsWorkspaceGuiModel'

export default function ComplianceOperationsSidebarNavigation({
  collapsed, onNavigate,
}: { collapsed: boolean; onNavigate: () => void }) {
  const runtime = useComplianceWorkspace()
  const location = useLocation()
  const navigate = useNavigate()
  const session = useContext(ArtySessionContext)
  const entries = [...complianceWorkspaceNavigation(runtime.access, runtime.scope)]
  if (session && !session.busy && !session.initializing && canEnterArtimation(session.context?.permissions)) entries.push({ key: 'artimation', label: 'Artimation', path: artimationRoot, enabled: true })
  const selected = isComplianceOperationsLocation(location.pathname)
  const [expanded, setExpanded] = useState(true)
  const [anchor, setAnchor] = useState<HTMLElement | null>(null)
  const choose = (path: string) => { navigate(path); onNavigate(); setAnchor(null) }
  return (
    <Box component="li" sx={{ listStyle: 'none' }}>
      <Tooltip title={collapsed ? 'Compliance Operations' : ''} placement="right">
        <ListItemButton selected={selected}
          aria-label="Compliance Operations navigation"
          aria-expanded={collapsed ? anchor !== null : expanded}
          onClick={event => collapsed ? setAnchor(event.currentTarget) : setExpanded(value => !value)}
          sx={{ minHeight: 48, px: collapsed ? 1.35 : 1.5 }}>
          <ListItemIcon sx={{ minWidth: collapsed ? 0 : 34, justifyContent: 'center',
            color: selected ? 'primary.main' : 'text.secondary' }}><VerifiedUserRoundedIcon /></ListItemIcon>
          {!collapsed && <>
            <ListItemText primary="Compliance Operations"
              slotProps={{ primary: { sx: { fontSize: '0.95rem', fontWeight: 700 } } }} />
            {expanded ? <ExpandLessRoundedIcon /> : <ExpandMoreRoundedIcon />}
          </>}
        </ListItemButton>
      </Tooltip>
      <Collapse in={!collapsed && expanded}>
        <List disablePadding aria-label="Compliance Operations sections" sx={{ pl: 1 }}>
          {runtime.loading && entries.length === 0 &&
            <Typography role="status" variant="body2" sx={{ p: 1 }}>Loading access</Typography>}
          {runtime.error && entries.length === 0 &&
            <ListItemButton onClick={runtime.refresh}><ListItemText primary="Refresh access" /></ListItemButton>}
          {entries.map(entry => (
            <Tooltip key={entry.key} title={entry.unavailableReason ?? ''} placement="right">
              <Box tabIndex={!entry.enabled ? 0 : undefined}
                role={!entry.enabled ? 'group' : undefined}
                aria-label={!entry.enabled ? `${entry.label}: ${entry.unavailableReason}` : undefined}>
                <ListItemButton disabled={!entry.enabled}
                  selected={complianceNavigationSelected(entry, location.pathname)}
                  aria-current={complianceNavigationSelected(entry, location.pathname) ? 'page' : undefined}
                  onClick={() => choose(entry.path)} sx={{ minHeight: 44, pl: 3, pr: 1 }}>
                  <ListItemText primary={entry.label}
                    slotProps={{ primary: { sx: { fontSize: '0.95rem', overflowWrap: 'anywhere', fontWeight: 550 } } }} />
                </ListItemButton>
              </Box>
            </Tooltip>
          ))}
        </List>
      </Collapse>
      <Menu anchorEl={anchor} open={collapsed && anchor !== null} onClose={() => setAnchor(null)}
        anchorOrigin={{ vertical: 'top', horizontal: 'right' }}
        transformOrigin={{ vertical: 'top', horizontal: 'left' }}>
        {entries.map(entry => <MenuItem key={entry.key} disabled={!entry.enabled}
          selected={complianceNavigationSelected(entry, location.pathname)}
          onClick={() => choose(entry.path)} sx={{ minHeight: 44 }}>
          <ListItemText primary={entry.label} secondary={entry.unavailableReason} />
        </MenuItem>)}
        {entries.length === 0 && <MenuItem disabled>{runtime.loading ? 'Loading access' : 'No authorized sections'}</MenuItem>}
      </Menu>
    </Box>
  )
}
