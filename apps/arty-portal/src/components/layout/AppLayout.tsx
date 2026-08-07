import {
  AppBar,
  Box,
  CssBaseline,
  Divider,
  Drawer,
  List,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  Toolbar,
  Typography,
} from '@mui/material'

import DashboardOutlinedIcon from '@mui/icons-material/DashboardOutlined'
import FolderOutlinedIcon from '@mui/icons-material/FolderOutlined'
import AssignmentOutlinedIcon from '@mui/icons-material/AssignmentOutlined'
import AssessmentOutlinedIcon from '@mui/icons-material/AssessmentOutlined'
import SettingsOutlinedIcon from '@mui/icons-material/SettingsOutlined'

const drawerWidth = 240

const navigationItems = [
  {
    text: 'Dashboard',
    icon: <DashboardOutlinedIcon />,
  },
  {
    text: 'Artifacts',
    icon: <FolderOutlinedIcon />,
  },
  {
    text: 'Assessments',
    icon: <AssignmentOutlinedIcon />,
  },
  {
    text: 'Reports',
    icon: <AssessmentOutlinedIcon />,
  },
  {
    text: 'Settings',
    icon: <SettingsOutlinedIcon />,
  },
]

export default function AppLayout() {
  return (
    <Box sx={{ display: 'flex' }}>
      <CssBaseline />

      <AppBar
        position="fixed"
        elevation={0}
        sx={{
          zIndex: (theme) => theme.zIndex.drawer + 1,
        }}
      >
        <Toolbar>
          <Typography variant="h6" noWrap component="div">
            ArtyCompliance
          </Typography>

          <Box sx={{ flexGrow: 1 }} />

          <Typography variant="body2">
            Development Environment
          </Typography>
        </Toolbar>
      </AppBar>

      <Drawer
        variant="permanent"
        sx={{
          width: drawerWidth,
          flexShrink: 0,
          [`& .MuiDrawer-paper`]: {
            width: drawerWidth,
            boxSizing: 'border-box',
          },
        }}
      >
        <Toolbar />

        <Box sx={{ overflow: 'auto' }}>
          <List>
            {navigationItems.map((item) => (
              <ListItemButton key={item.text}>
                <ListItemIcon>
                  {item.icon}
                </ListItemIcon>

                <ListItemText primary={item.text} />
              </ListItemButton>
            ))}
          </List>

          <Divider />
        </Box>
      </Drawer>

      <Box
        component="main"
        sx={{
          flexGrow: 1,
          bgcolor: 'background.default',
          minHeight: '100vh',
          p: 3,
        }}
      >
        <Toolbar />

        <Typography variant="h4" gutterBottom>
          Dashboard
        </Typography>

        <Typography variant="body1" color="text.secondary">
          Welcome to your ArtyCompliance workspace.
        </Typography>
      </Box>
    </Box>
  )
}