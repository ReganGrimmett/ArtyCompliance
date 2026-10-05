import ComplianceOperationsWorkspaceProvider from '../../features/compliance/context/ComplianceOperationsWorkspaceProvider'
import ComplianceOperationsWorkspaceChrome from '../../features/compliance/components/workspace/ComplianceOperationsWorkspaceChrome'
import ComplianceOperationsSidebarNavigation from '../../features/compliance/components/workspace/ComplianceOperationsSidebarNavigation'
import ApplicationUserAdministrationNavigation from '../../features/admin/users/ApplicationUserAdministrationNavigation'
import WorkspaceSettingsProvider from '../../features/settings/WorkspaceSettingsProvider'
import { useWorkspaceSettingsCatalog } from '../../features/settings/WorkspaceSettingsContext'
import { useState } from 'react'
import {
  AppBar,
  Avatar,
  Box,
  Chip,
  Divider,
  Drawer,
  IconButton,
  List,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  Menu,
  MenuItem,
  Stack,
  Toolbar,
  Tooltip,
  Typography,
  useMediaQuery,
} from '@mui/material'
import { useTheme } from '@mui/material/styles'

import AutoAwesomeRoundedIcon from '@mui/icons-material/AutoAwesomeRounded'
import AssignmentRoundedIcon from '@mui/icons-material/AssignmentRounded'
import Inventory2RoundedIcon from '@mui/icons-material/Inventory2Rounded'
import AnalyticsRoundedIcon from '@mui/icons-material/AnalyticsRounded'
import SettingsRoundedIcon from '@mui/icons-material/SettingsRounded'
import HomeRoundedIcon from '@mui/icons-material/HomeRounded'
import BusinessRoundedIcon from '@mui/icons-material/BusinessRounded'
import AccountTreeRoundedIcon from '@mui/icons-material/AccountTreeRounded'
import DescriptionRoundedIcon from '@mui/icons-material/DescriptionRounded'
import VerifiedUserRoundedIcon from '@mui/icons-material/VerifiedUserRounded'
import TaskAltRoundedIcon from '@mui/icons-material/TaskAltRounded'
import ReportProblemRoundedIcon from '@mui/icons-material/ReportProblemRounded'
import HandshakeRoundedIcon from '@mui/icons-material/HandshakeRounded'
import CalendarMonthRoundedIcon from '@mui/icons-material/CalendarMonthRounded'
import AutoModeRoundedIcon from '@mui/icons-material/AutoModeRounded'
import HubRoundedIcon from '@mui/icons-material/HubRounded'
import MenuRoundedIcon from '@mui/icons-material/MenuRounded'
import ChevronLeftRoundedIcon from '@mui/icons-material/ChevronLeftRounded'
import DarkModeOutlinedIcon from '@mui/icons-material/DarkModeOutlined'
import LightModeOutlinedIcon from '@mui/icons-material/LightModeOutlined'
import LogoutRoundedIcon from '@mui/icons-material/LogoutRounded'
import SwapHorizRoundedIcon from '@mui/icons-material/SwapHorizRounded'
import KeyboardArrowDownRoundedIcon from '@mui/icons-material/KeyboardArrowDownRounded'

import {
  Outlet,
  useLocation,
  useNavigate,
} from 'react-router-dom'


import GovernedRichTextReferenceContextualViewer
  from '../richtext/GovernedRichTextReferenceContextualViewer'
import { useArtyTheme } from '../../app/ThemeModeContext'
import { useArtySession } from '../../auth/ArtySessionContext'

import DeveloperViewToggle from '../../features/shared/enterprise/components/DeveloperViewToggle'
import { useAccountCapabilities } from '../../features/shared/enterprise/hooks/useAccountCapabilities'

import {
  workspaceAccessKind,
  workspaceAccessLabel,
  workspaceAccessSource,
} from '../../auth/workspacePresentation'

import {
  navigationForPermissions,
  navigationForAccountType,
  settingsNavigation,
} from '../../app/navigation'
const expandedWidth = 232
const largeExpandedWidth = 248
const collapsedWidth = 68
const largeCollapsedWidth = 72

function navigationIcon(
  icon:
    | 'home'
    | 'assessment'
    | 'organization'
    | 'framework'
    | 'document'
    | 'artifact'
    | 'compliance'
    | 'task'
    | 'finding'
    | 'report'
    | 'agreement'
    | 'calendar'
    | 'automation'
    | 'provider'
    | 'admin',
) {

  switch(icon){

    case 'home':
      return <HomeRoundedIcon />

    case 'assessment':
      return <AssignmentRoundedIcon />

    case 'organization':
      return <BusinessRoundedIcon />

    case 'framework':
      return <AccountTreeRoundedIcon />

    case 'document':
      return <DescriptionRoundedIcon />

    case 'artifact':
      return <Inventory2RoundedIcon />

    case 'compliance':
      return <VerifiedUserRoundedIcon />

    case 'task':
      return <TaskAltRoundedIcon />

    case 'finding':
      return <ReportProblemRoundedIcon />

    case 'report':
      return <AnalyticsRoundedIcon />

    case 'agreement':
      return <HandshakeRoundedIcon />

    case 'calendar':
      return <CalendarMonthRoundedIcon />

    case 'automation':
      return <AutoModeRoundedIcon />

    case 'provider':
      return <HubRoundedIcon />

    case 'admin':
      return <SettingsRoundedIcon />

  }

}

function AppLayoutContent() {
  const settingsCatalog = useWorkspaceSettingsCatalog()
  const navigate = useNavigate()
  const location = useLocation()
  const artifactDetail = /^\/artifacts\/[^/]+$/.test(location.pathname)
  const theme = useTheme()

  const mobile =
    useMediaQuery(
      theme.breakpoints.down('sm'),
    )

  const largeDisplay =
    useMediaQuery(
      theme.breakpoints.up('xl'),
    )

  const [collapsed, setCollapsed] =
    useState(false)

  const [mobileOpen, setMobileOpen] =
    useState(false)

  const [menuAnchor, setMenuAnchor] =
    useState<null | HTMLElement>(null)

  const {
    mode,
    toggleMode,
  } = useArtyTheme()

  const {
    account,
    context,
    workspaceSessionKey,
    chooseWorkspace,
    signOut,
  } = useArtySession()

  const {
    mode: developerViewMode,
    capabilities: accountCapabilities,
  } = useAccountCapabilities()

  const visibleNavigation =
    navigationForPermissions(
      navigationForAccountType(
        developerViewMode,
      ),
      context?.permissions,
      accountCapabilities,
    ).filter(item => item.icon !== 'admin' && item.path !== '/tasks' && item.path !== '/findings')

  const settingsVisible =
    navigationForPermissions(
      settingsNavigation,
      context?.permissions,
      accountCapabilities,
    ).length > 0 || settingsCatalog.entries.length > 0

  const width =
    collapsed
      ? (
          largeDisplay
            ? largeCollapsedWidth
            : collapsedWidth
        )
      : (
          largeDisplay
            ? largeExpandedWidth
            : expandedWidth
        )

  const drawerContent = (
    <Box
      sx={{
        height: '100%',
        display: 'flex',
        flexDirection: 'column',
        p: 1.5,
      }}
    >

      <Stack
        direction="row"
        style={{ alignItems: 'center' }}
        spacing={1.4}
        sx={{
          height: {
            xs: 56,
            xl: 62,
          },
          px: 1,
        }}
      >
        <Box
          sx={{
            width: {
              xs: 36,
              xl: 40,
            },

            height: {
              xs: 36,
              xl: 40,
            },
            flexShrink: 0,
            display: 'grid',
            placeItems: 'center',
            borderRadius: 2.5,
            color: '#fff',
            background:
              'linear-gradient(135deg, #5367F8, #735CF6)',
            boxShadow:
              '0 8px 24px rgba(83,103,248,0.25)',
          }}
        >
          <AutoAwesomeRoundedIcon />
        </Box>

        {!collapsed && (
          <Typography
            sx={{
              fontWeight: 800,

              fontSize: {
                md: 15,
                xl: 17,
              },

              letterSpacing:
                '-0.025em',
            }}
          >
            ArtyCompliance
          </Typography>
        )}
      </Stack>

      {!collapsed && context && (
        <Box
          onClick={chooseWorkspace}
          title="Switch workspace"
          sx={{
            mx: 0.7,
            mt: 1,
            mb: 2,
            p: 1.5,
            borderRadius: 2.5,
            bgcolor:
              mode === 'dark'
                ? 'rgba(139,156,255,0.10)'
                : '#EEF1FF',
            border: '1px solid',
            borderColor:
              mode === 'dark'
                ? 'rgba(139,156,255,0.24)'
                : 'rgba(83,103,248,0.20)',
            color: 'text.primary',
            cursor: 'pointer',
            transition:
              'background-color 160ms ease, transform 160ms ease',
            '&:hover': {
              bgcolor:
                mode === 'dark'
                  ? 'rgba(139,156,255,0.16)'
                  : '#E3E8FF',
              borderColor: 'primary.main',
              transform:
                'translateY(-1px)',
            },
          }}
        >
          <Stack
            direction="row"
            style={{
              justifyContent:
                'space-between',
              alignItems:
                'center',
            }}
          >
            <Typography
              variant="caption"
              color="text.secondary"
            >
              WORKSPACE
            </Typography>

            <Typography
              variant="caption"
              color="primary.main"
              sx={{ fontWeight: 700 }}
            >
              SWITCH
            </Typography>
          </Stack>

          <Typography
            variant="body2"
            noWrap
            sx={{
              mt: 0.4,
              fontWeight: 700,
            }}
          >
            {context.targetOrganizationName}
          </Typography>

          <Typography
            variant="caption"
            color="text.secondary"
            noWrap
            sx={{
              display: 'block',
              mt: 0.35,
            }}
          >
            {workspaceAccessSource(
              context,
            )}
          </Typography>

          <Stack
            direction="row"
            spacing={0.75}
            sx={{
              mt: 1,
              flexWrap: 'wrap',
            }}
          >
            <Chip
              size="small"
              label={workspaceAccessKind(
                context,
              )}
              sx={{
                height: 22,
                fontSize: 10.5,
              }}
            />

            <Chip
              size="small"
              variant="outlined"
              label={workspaceAccessLabel(
                context,
              )}
              sx={{
                height: 22,
                maxWidth: '100%',
                fontSize: 10.5,
              }}
            />
          </Stack>
        </Box>
      )}

      <List sx={{ px: 0.25 }}>
        {visibleNavigation.map(item => {
          if (item.path === '/compliance') return (
            <ComplianceOperationsSidebarNavigation key={item.path} collapsed={collapsed}
              onNavigate={() => setMobileOpen(false)} />
          )
          const selected =
            location.pathname === item.path
            || location.pathname.startsWith(
              `${item.path}/`,
            )

          return (
            <Tooltip
              key={item.path}
              title={
                collapsed
                  ? item.label
                  : ''
              }
              placement="right"
            >
              <ListItemButton
                selected={selected}
                onClick={() => {
                  navigate(item.path)
                  setMobileOpen(false)
                }}
                sx={{
                  minHeight: {
                    md: 42,
                    xl: 46,
                  },
                  px: collapsed
                    ? 1.35
                    : 1.5,
                }}
              >
                <ListItemIcon
                  sx={{
                    minWidth: collapsed
                      ? 0
                      : 34,
                    justifyContent:
                      'center',
                    color: selected
                      ? 'primary.main'
                      : 'text.secondary',
                  }}
                >
                  {navigationIcon(
                    item.icon,
                  )}
                </ListItemIcon>

                {!collapsed && (
                  <ListItemText
                    primary={item.label}
                    slotProps={{ primary: { sx: { fontSize: 13, fontWeight: selected ? 700 : 550 } } }}
                  />
                )}
              </ListItemButton>
            </Tooltip>
          )
        })}
      </List>
      <ApplicationUserAdministrationNavigation
        collapsed={collapsed}
        onNavigate={() => setMobileOpen(false)}
      />

      <Box sx={{ flex: 1 }} />

      <Divider sx={{ my: 1 }} />

      {settingsVisible && (
        <Tooltip
          title={
            collapsed
              ? 'Settings'
              : ''
          }
          placement="right"
        >
          <ListItemButton
            selected={
              location.pathname ===
              '/settings'
            }
            onClick={() =>
              navigate('/settings')
            }
          >
            <ListItemIcon
              sx={{
                minWidth: collapsed
                  ? 0
                  : 40,
                justifyContent:
                  'center',
              }}
            >
              <SettingsRoundedIcon />
            </ListItemIcon>

            {!collapsed && (
              <ListItemText
                primary="Settings"
              />
            )}
          </ListItemButton>
        </Tooltip>
      )}

      {!mobile && (
        <IconButton
          onClick={() =>
            setCollapsed(value => !value)
          }
          sx={{
            alignSelf: collapsed
              ? 'center'
              : 'flex-end',
            mt: 1,
          }}
        >
          {collapsed
            ? <MenuRoundedIcon />
            : <ChevronLeftRoundedIcon />}
        </IconButton>
      )}
    </Box>
  )

  return (
    <Box
      sx={{
        minHeight: '100vh',
        display: 'flex',
      }}
    >
      {mobile ? (
        <Drawer
          open={mobileOpen}
          onClose={() =>
            setMobileOpen(false)
          }
          ModalProps={{
            keepMounted: true,
          }}
          sx={{
            '& .MuiDrawer-paper': {
              width: expandedWidth,
            },
          }}
        >
          {drawerContent}
        </Drawer>
      ) : (
        <Drawer
          variant="permanent"
          sx={{
            width,
            flexShrink: 0,
            '& .MuiDrawer-paper': {
              width,
              boxSizing: 'border-box',
              transition:
                theme.transitions.create(
                  'width',
                ),
            },
          }}
        >
          {drawerContent}
        </Drawer>
      )}

      <AppBar
        elevation={0}
        color="transparent"
        sx={{
          borderBottom: '1px solid',
          borderColor: 'divider',
          ml: mobile ? 0 : `${width}px`,
          width: mobile
            ? '100%'
            : `calc(100% - ${width}px)`,
          transition:
            theme.transitions.create([
              'margin',
              'width',
            ]),
        }}
      >
        <Toolbar
          sx={{
            minHeight: {
              xs: '56px !important',
              md: '60px !important',
              xl: '64px !important',
            },
            px: {
              xs: 2,
              md: 3,
            },
          }}
        >
          {mobile && (
            <IconButton
              edge="start"
              onClick={() =>
                setMobileOpen(true)
              }
              sx={{ mr: 1 }}
            >
              <MenuRoundedIcon />
            </IconButton>
          )}

          <Box
            sx={{
              flex: 1,
              minWidth: 0,
            }}
          >
            <Typography
              variant="body2"
              noWrap
              sx={{
                fontWeight: 700,
              }}
            >
              {context?.targetOrganizationName}
            </Typography>

            {context && (
              <Typography
                variant="caption"
                color="text.secondary"
                noWrap
                sx={{
                  display: {
                    xs: 'none',
                    sm: 'block',
                  },
                }}
              >
                {workspaceAccessLabel(
                  context,
                )}
                {' | '}
                {workspaceAccessSource(
                  context,
                )}
              </Typography>
            )}
          </Box>


          <Stack



            direction="row"
            style={{ alignItems: 'center' }}
            spacing={1}
          >
              <DeveloperViewToggle />

              <Chip
                size="small"
                label={`DEV: ${developerViewMode === 'provider' ? 'Provider View' : 'Organization View'}`}
                variant="outlined"
              />

            <Tooltip
              title={
                mode === 'dark'
                  ? 'Use light theme'
                  : 'Use dark theme'
              }
            >
              <IconButton
                onClick={toggleMode}
              >
                {mode === 'dark'
                  ? <LightModeOutlinedIcon />
                  : <DarkModeOutlinedIcon />}
              </IconButton>
            </Tooltip>

            <Box
              onClick={event =>
                setMenuAnchor(
                  event.currentTarget,
                )
              }
              sx={{
                display: 'flex',
                alignItems: 'center',
                gap: 1.2,
                pl: 0.8,
                cursor: 'pointer',
              }}
            >
              <Avatar
                sx={{
                  width: 32,
                  height: 32,
                  bgcolor: 'primary.main',
                  fontSize: 13,
                  fontWeight: 700,
                }}
              >
                {(account?.name ?? 'A')
                  .charAt(0)
                  .toUpperCase()}
              </Avatar>

              <Box
                sx={{
                  display: {
                    xs: 'none',
                    sm: 'block',
                  },
                }}
              >
                <Typography
                  variant="body2"
                  sx={{ fontWeight: 700, lineHeight: 1.2 }}
                >
                  {account?.name
                    ?? 'Arty User'}
                </Typography>

                <Typography
                  variant="caption"
                  color="text.secondary"
                >
                  {context?.role}
                </Typography>
              </Box>

              <KeyboardArrowDownRoundedIcon
                fontSize="small"
              />
            </Box>
          </Stack>
        </Toolbar>
      </AppBar>

      <Menu
        anchorEl={menuAnchor}
        open={Boolean(menuAnchor)}
        onClose={() =>
          setMenuAnchor(null)
        }
        slotProps={{ paper: { sx: { mt: 1, minWidth: 190 } } }}
      >
        <MenuItem
          onClick={() => {
            toggleMode()
            setMenuAnchor(null)
          }}
        >
          <ListItemIcon>
            {mode === 'dark'
              ? <LightModeOutlinedIcon />
              : <DarkModeOutlinedIcon />}
          </ListItemIcon>

          {mode === 'dark'
            ? 'Light theme'
            : 'Dark theme'}
        </MenuItem>

        <MenuItem
          onClick={() => {
            setMenuAnchor(null)
            chooseWorkspace()
          }}
        >
          <ListItemIcon>
            <SwapHorizRoundedIcon />
          </ListItemIcon>

          <span>Switch workspace</span>
        </MenuItem>

        <Divider />

        <MenuItem
          onClick={() =>
            void signOut()
          }
        >
          <ListItemIcon>
            <LogoutRoundedIcon />
          </ListItemIcon>
          Sign out
        </MenuItem>
      </Menu>

      <Box
        component="main"
        sx={{
          flex: 1,
          minWidth: 0,
          pt: {
            xs: artifactDetail ? '57px' : '68px',
            md: artifactDetail ? '61px' : '72px',
            xl: artifactDetail ? '65px' : '78px',
          },
        }}
      >
        <Box
          sx={{
            width: '100%',
            maxWidth:
              'var(--arty-content-max)',
            mx: 'auto',
            p: {
              xs: 2,
              sm: 2.5,
              lg: 3,
              xl: 3.5,
            },
            ...(artifactDetail ? { py: { xs: 2, sm: 1.5 } } : {}),
          }}
        >
          <ComplianceOperationsWorkspaceChrome key={workspaceSessionKey ?? 'no-workspace'}>
            <Outlet key={workspaceSessionKey ?? 'no-workspace'} />
          </ComplianceOperationsWorkspaceChrome>
          <GovernedRichTextReferenceContextualViewer />
        </Box>
      </Box>
    </Box>
  )
}

export default function AppLayout() {
  return (
    <WorkspaceSettingsProvider>
      <ComplianceOperationsWorkspaceProvider>
        <AppLayoutContent />
      </ComplianceOperationsWorkspaceProvider>
    </WorkspaceSettingsProvider>
  )
}
