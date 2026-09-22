import { List, ListItemButton, ListItemIcon, ListItemText, ListSubheader, Tooltip } from '@mui/material'
import PeopleOutlineRoundedIcon from '@mui/icons-material/PeopleOutlineRounded'
import { useLocation, useNavigate } from 'react-router-dom'
import { useArtySession } from '../../../auth/ArtySessionContext'
import { applicationUsersScope, applicationUsersBasePath } from './applicationUsersModel'

export default function ApplicationUserAdministrationNavigation({
  collapsed, onNavigate,
}: Readonly<{ collapsed: boolean; onNavigate: () => void }>) {
  const { context, workspaceSessionKey } = useArtySession()
  const location = useLocation()
  const navigate = useNavigate()
  if (!applicationUsersScope(context, workspaceSessionKey)) return null
  const selected = location.pathname === applicationUsersBasePath ||
    location.pathname.startsWith(`${applicationUsersBasePath}/`)
  return (
    <List component="nav" aria-label="Administration"
      subheader={collapsed ? undefined : <ListSubheader sx={{ bgcolor: 'transparent' }}>Admin</ListSubheader>}>
      <Tooltip title={collapsed ? 'Admin Users' : ''} placement="right">
        <ListItemButton selected={selected} aria-label="Admin Users" aria-current={selected ? 'page' : undefined}
          onClick={() => { navigate(applicationUsersBasePath); onNavigate() }}
          sx={{ minHeight: 44, pl: collapsed ? 1.25 : 2.5 }}>
          <ListItemIcon sx={{ minWidth: collapsed ? 0 : 34 }}><PeopleOutlineRoundedIcon /></ListItemIcon>
          {!collapsed && <ListItemText primary="Users" />}
        </ListItemButton>
      </Tooltip>
    </List>
  )
}
