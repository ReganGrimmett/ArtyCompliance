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
import DashboardRoundedIcon from '@mui/icons-material/DashboardRounded'
import AssignmentRoundedIcon from '@mui/icons-material/AssignmentRounded'
import Inventory2RoundedIcon from '@mui/icons-material/Inventory2Rounded'
import AnalyticsRoundedIcon from '@mui/icons-material/AnalyticsRounded'
import SettingsRoundedIcon from '@mui/icons-material/SettingsRounded'
import MenuRoundedIcon from '@mui/icons-material/MenuRounded'
import ChevronLeftRoundedIcon from '@mui/icons-material/ChevronLeftRounded'
import DarkModeOutlinedIcon from '@mui/icons-material/DarkModeOutlined'
import LightModeOutlinedIcon from '@mui/icons-material/LightModeOutlined'
import LogoutRoundedIcon from '@mui/icons-material/LogoutRounded'
import KeyboardArrowDownRoundedIcon from '@mui/icons-material/KeyboardArrowDownRounded'

import {
  Outlet,
  useLocation,
  useNavigate,
} from 'react-router-dom'

import { useArtyTheme } from '../../app/ThemeModeContext'
import { useArtySession } from '../../auth/ArtySessionContext'

const expandedWidth = 272
const collapsedWidth = 86

const navigation = [
  {
    label: 'Dashboard',
    path: '/dashboard',
    icon: <DashboardRoundedIcon />,
  },
  {
    label: 'Assessments',
    path: '/assessments',
    icon: <AssignmentRoundedIcon />,
  },
  {
    label: 'Artifacts',
    path: '/artifacts',
    icon: <Inventory2RoundedIcon />,
  },
  {
    label: 'Reports',
    path: '/reports',
    icon: <AnalyticsRoundedIcon />,
  },
]

export default function AppLayout() {
  const navigate = useNavigate()
  const location = useLocation()
  const theme = useTheme()

  const mobile =
    useMediaQuery(
      theme.breakpoints.down('md'),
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
    signOut,
  } = useArtySession()

  const width =
    collapsed
      ? collapsedWidth
      : expandedWidth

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
          height: 64,
          px: 1,
        }}
      >
        <Box
          sx={{
            width: 40,
            height: 40,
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
            sx={{ fontWeight: 800, fontSize: 18, letterSpacing: '-0.025em' }}
          >
            ArtyCompliance
          </Typography>
        )}
      </Stack>

      {!collapsed && context && (
        <Box
          sx={{
            mx: 0.7,
            mt: 1,
            mb: 2,
            p: 1.5,
            borderRadius: 2.5,
            bgcolor: 'action.hover',
          }}
        >
          <Typography
            variant="caption"
            color="text.secondary"
          >
            WORKSPACE
          </Typography>

          <Typography
            variant="body2"
            noWrap sx={{ mt: 0.4, fontWeight: 700 }}
          >
            {context.organizationName}
          </Typography>

          <Chip
            size="small"
            label={context.role}
            sx={{
              mt: 1,
              height: 24,
              fontSize: 11,
            }}
          />
        </Box>
      )}

      <List sx={{ px: 0.25 }}>
        {navigation.map(item => {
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
                  minHeight: 46,
                  px: collapsed
                    ? 1.35
                    : 1.5,
                }}
              >
                <ListItemIcon
                  sx={{
                    minWidth: collapsed
                      ? 0
                      : 40,
                    justifyContent:
                      'center',
                    color: selected
                      ? 'primary.main'
                      : 'text.secondary',
                  }}
                >
                  {item.icon}
                </ListItemIcon>

                {!collapsed && (
                  <ListItemText
                    primary={item.label}
                    slotProps={{ primary: { sx: { fontSize: 14, fontWeight: selected ? 700 : 550 } } }}
                  />
                )}
              </ListItemButton>
            </Tooltip>
          )
        })}
      </List>

      <Box sx={{ flex: 1 }} />

      <Divider sx={{ my: 1 }} />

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
              justifyContent: 'center',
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
            minHeight: '68px !important',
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

          <Box sx={{ flex: 1 }}>
            <Typography
              variant="body2"
              color="text.secondary"
            >
              {context?.organizationName}
            </Typography>
          </Box>

          <Stack
            direction="row"
            style={{ alignItems: 'center' }}
            spacing={1}
          >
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
                  width: 36,
                  height: 36,
                  bgcolor: 'primary.main',
                  fontSize: 14,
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
        slotProps={{ paper: { sx: { mt: 1, minWidth: 220 } } }}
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
          pt: '68px',
        }}
      >
        <Box
          sx={{
            width: '100%',
            maxWidth: 1600,
            mx: 'auto',
            p: {
              xs: 2,
              sm: 3,
              xl: 4,
            },
          }}
        >
          <Outlet />
        </Box>
      </Box>
    </Box>
  )
}
