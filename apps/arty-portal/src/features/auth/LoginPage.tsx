import {
  useMemo,
  useState,
} from 'react'

import {
  Alert,
  Avatar,
  Box,
  Button,
  Chip,
  CircularProgress,
  IconButton,
  Paper,
  Stack,
  TextField,
  Typography,
} from '@mui/material'
import MicrosoftIcon from '@mui/icons-material/Microsoft'
import AutoAwesomeRoundedIcon from '@mui/icons-material/AutoAwesomeRounded'
import DarkModeOutlinedIcon from '@mui/icons-material/DarkModeOutlined'
import LightModeOutlinedIcon from '@mui/icons-material/LightModeOutlined'
import ArrowForwardRoundedIcon from '@mui/icons-material/ArrowForwardRounded'
import SearchRoundedIcon from '@mui/icons-material/SearchRounded'
import {
  Navigate,
  useLocation,
} from 'react-router-dom'

import { useArtyTheme } from '../../app/ThemeModeContext'
import {
  useArtySession,
} from '../../auth/ArtySessionContext'

import {
  workspaceKey,
} from '../../auth/workspacePreferences'
import { readLoginReturnPath } from '../../auth/loginReturnPath'

import {
  workspaceAccessLabel,
  workspaceAccessSource,
} from '../../auth/workspacePresentation'
export default function LoginPage() {
  const location = useLocation()

  const {
    context,
    workspaces,
    preferredWorkspaceKey,
    initializing,
    busy,
    error,
    signIn,
    selectWorkspace,
  } = useArtySession()

  const {
    mode,
    toggleMode,
  } = useArtyTheme()

  const [
    workspaceSearch,
    setWorkspaceSearch,
  ] = useState('')

  const visibleWorkspaces =
    useMemo(() => {
      const search =
        workspaceSearch
          .trim()
          .toLocaleLowerCase()

      if (!search) {
        return workspaces
      }

      return workspaces.filter(
        workspace => {
          const searchable = [
            workspace.targetOrganizationName,
            workspace.actorOrganizationName,
            workspace.role,
            workspace.designation,
            workspaceAccessLabel(workspace),
          ]
            .filter(Boolean)
            .join(' ')
            .toLocaleLowerCase()

          return searchable.includes(
            search,
          )
        },
      )
    }, [
      workspaceSearch,
      workspaces,
    ])

  if (initializing) {
    return (
      <Box
        sx={{
          minHeight: '100vh',
          display: 'grid',
          placeItems: 'center',
          bgcolor:
            'background.default',
          px: 3,
        }}
      >
        <Stack
          spacing={2}
          sx={{
            alignItems: 'center',
            textAlign: 'center',
          }}
        >
          <Avatar
            sx={{
              width: 48,
              height: 48,
              bgcolor:
                'primary.main',
            }}
          >
            <AutoAwesomeRoundedIcon />
          </Avatar>

          <CircularProgress
            size={28}
            thickness={4}
          />

          <Box>
            <Typography
              variant="h6"
              sx={{
                fontWeight: 750,
              }}
            >
              Opening Arty
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
              sx={{
                mt: 0.5,
              }}
            >
              Establishing your secure
              workspace...
            </Typography>
          </Box>
        </Stack>
      </Box>
    )
  }
  if (context) {
    return (
      <Navigate
        to={
          readLoginReturnPath(
            location.search,
          ) ?? '/dashboard'
        }
        replace
      />
    )
  }

  return (
    <Box
      sx={{
        minHeight: '100vh',
        display: 'grid',
        gridTemplateColumns: {
          xs: '1fr',
          lg: '1.05fr 0.95fr',
        },
        position: 'relative',
        overflow: 'hidden',
      }}
    >
      <IconButton
        onClick={toggleMode}
        sx={{
          position: 'absolute',
          top: 22,
          right: 22,
          zIndex: 3,
          bgcolor: 'background.paper',
          border: '1px solid',
          borderColor: 'divider',
        }}
      >
        {mode === 'dark'
          ? <LightModeOutlinedIcon />
          : <DarkModeOutlinedIcon />}
      </IconButton>

      <Box
        sx={{
          display: {
            xs: 'none',
            lg: 'flex',
          },
          p: 7,
          minHeight: '100vh',
          position: 'relative',
          flexDirection: 'column',
          justifyContent: 'space-between',
          color: '#fff',
          background:
            'linear-gradient(145deg, #111A42 0%, #303FA8 48%, #5367F8 100%)',
          overflow: 'hidden',
          '&::before': {
            content: '""',
            position: 'absolute',
            width: 560,
            height: 560,
            borderRadius: '50%',
            top: -180,
            right: -170,
            background:
              'rgba(255,255,255,0.08)',
          },
          '&::after': {
            content: '""',
            position: 'absolute',
            width: 420,
            height: 420,
            borderRadius: '50%',
            bottom: -220,
            left: -120,
            background:
              'rgba(86,217,198,0.12)',
          },
        }}
      >
        <Stack
          direction="row"
          spacing={1.5}
          style={{ alignItems: 'center' }}
          sx={{ zIndex: 1 }}
        >
          <Box
            sx={{
              width: 42,
              height: 42,
              borderRadius: 2.5,
              display: 'grid',
              placeItems: 'center',
              bgcolor:
                'rgba(255,255,255,0.14)',
              backdropFilter: 'blur(12px)',
            }}
          >
            <AutoAwesomeRoundedIcon />
          </Box>

          <Typography
            variant="h5"
            sx={{ fontWeight: 800 }}
          >
            ArtyCompliance
          </Typography>
        </Stack>

        <Box
          sx={{
            zIndex: 1,
            maxWidth: 610,
          }}
        >
          <Chip
            label="Compliance, reimagined."
            sx={{
              mb: 3,
              color: '#fff',
              bgcolor:
                'rgba(255,255,255,0.12)',
            }}
          />

          <Typography
            sx={{
              fontSize: {
                lg: 42,
                xl: 50,
              },
              fontWeight: 800,
              lineHeight: 1.03,
              letterSpacing: '-0.05em',
            }}
          >
            Compliance work
            without the chaos.
          </Typography>

          <Typography
            sx={{
              mt: 3,
              maxWidth: 520,
              fontSize: 15,
              color:
                'rgba(255,255,255,0.72)',
              lineHeight: 1.7,
            }}
          >
            One secure workspace for
            assessments, evidence,
            artifacts, automation, and
            assurance.
          </Typography>
        </Box>

        <Typography
          variant="body2"
          sx={{
            zIndex: 1,
            color:
              'rgba(255,255,255,0.55)',
          }}
        >
          Secure multi tenant compliance platform
        </Typography>
      </Box>

      <Box
        sx={{
          display: 'grid',
          placeItems: 'center',
          px: {
            xs: 2.5,
            sm: 5,
            lg: 8,
          },
          py: 8,
        }}
      >
        <Box
          sx={{
            width: '100%',
            maxWidth: 500,
          }}
        >
          <Stack
            direction="row"
            spacing={1.5}
            style={{ alignItems: 'center' }}
            sx={{
              display: {
                xs: 'flex',
                lg: 'none',
              },
              mb: 6,
            }}
          >
            <Avatar
              sx={{
                bgcolor: 'primary.main',
              }}
            >
              <AutoAwesomeRoundedIcon />
            </Avatar>

            <Typography
              variant="h6"
              sx={{ fontWeight: 800 }}
            >
              ArtyCompliance
            </Typography>
          </Stack>

          <Typography
            variant="h4"
            sx={{ mb: 1.2 }}
          >
            {workspaces.length > 0
              ? 'Choose your workspace'
              : 'Welcome to Arty'}
          </Typography>

          <Typography
            color="text.secondary"
            sx={{
              mb: 4,
              lineHeight: 1.65,
            }}
          >
            {workspaces.length > 0
              ? 'Select the organization and access context you want to use.'
              : 'Sign in securely with your Microsoft account to continue to your compliance workspace.'}
          </Typography>

          {error && (
            <Alert
              severity="error"
              sx={{ mb: 3 }}
            >
              {error}
            </Alert>
          )}

          {workspaces.length === 0 ? (
            <Button
              fullWidth
              size="large"
              variant="contained"
              startIcon={<MicrosoftIcon />}
              disabled={busy}
              onClick={() => void signIn()}
              sx={{
                minHeight: 44,
                fontSize: 14,
              }}
            >
              {busy
                ? 'Signing in...'
                : 'Continue with Microsoft'}
            </Button>
          ) : (
            <Stack spacing={1.5}>
              {workspaces.length > 1 && (
                <TextField
                  fullWidth
                  size="small"
                  value={workspaceSearch}
                  onChange={event =>
                    setWorkspaceSearch(
                      event.target.value,
                    )
                  }
                  placeholder="Search workspaces"
                  slotProps={{
                    input: {
                      startAdornment: (
                        <SearchRoundedIcon
                          fontSize="small"
                          sx={{
                            mr: 1,
                            color:
                              'text.secondary',
                          }}
                        />
                      ),
                    },
                  }}
                />
              )}

              {visibleWorkspaces.map(
                workspace => (
                  <Paper
                    key={workspaceKey(workspace)}
                    variant="outlined"
                    onClick={() => {
                      if (!busy) {
                        void selectWorkspace(
                          workspace,
                        )
                      }
                    }}
                    sx={{
                      p: 2,
                      cursor:
                        busy
                          ? 'default'
                          : 'pointer',
                      opacity:
                        busy
                          ? 0.7
                          : 1,
                      transition:
                        'transform 160ms ease, border-color 160ms ease, box-shadow 160ms ease',
                      '&:hover': {
                        transform:
                          busy
                            ? 'none'
                            : 'translateY(-2px)',
                        borderColor:
                          busy
                            ? 'divider'
                            : 'primary.main',
                        boxShadow:
                          busy
                            ? 'none'
                            : '0 12px 35px rgba(83,103,248,0.10)',
                      },
                    }}
                  >
                    <Stack
                      direction="row"
                      style={{
                        alignItems:
                          'center',
                      }}
                      spacing={2}
                    >
                      <Avatar
                        sx={{
                          bgcolor:
                            'primary.main',
                        }}
                      >
                        {workspace
                          .targetOrganizationName
                          .charAt(0)
                          .toUpperCase()}
                      </Avatar>

                      <Box
                        sx={{
                          flex: 1,
                          minWidth: 0,
                        }}
                      >
                        <Typography
                          noWrap
                          sx={{
                            fontWeight: 700,
                          }}
                        >
                          {
                            workspace
                              .targetOrganizationName
                          }
                        </Typography>

                        <Typography
                          variant="body2"
                          color="text.secondary"
                          noWrap
                          sx={{ mt: 0.3 }}
                        >
                          {workspaceAccessSource(
                            workspace,
                          )}
                        </Typography>

                        <Stack
                          direction="row"
                          spacing={1}
                          sx={{
                            mt: 1,
                            flexWrap: 'wrap',
                          }}
                        >
                          {workspaceKey(
                            workspace,
                          ) ===
                            preferredWorkspaceKey && (
                            <Chip
                              size="small"
                              color="primary"
                              label="Recent"
                            />
                          )}

                          <Chip
                            size="small"
                            label={workspace.role}
                          />

                          <Chip
                            size="small"
                            variant="outlined"
                            label={workspaceAccessLabel(
                              workspace,
                            )}
                          />
                        </Stack>
                      </Box>

                      {busy
                        ? (
                          <CircularProgress
                            size={20}
                          />
                        )
                        : (
                          <ArrowForwardRoundedIcon
                            color="action"
                          />
                        )}
                    </Stack>
                  </Paper>
                ),
              )}
            </Stack>
          )}

          <Typography
            variant="caption"
            color="text.secondary"
            sx={{
              display: 'block',
              mt: 3,
              textAlign: 'center',
            }}
          >
            Authentication is protected by Microsoft Entra ID.
          </Typography>
        </Box>
      </Box>
    </Box>
  )
}
