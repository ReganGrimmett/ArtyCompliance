import ArtyActionButton from '../../components/actions/ArtyActionButton'
import { WorkspaceSettingsDirectory } from './WorkspaceSettingsNavigation'
import {
  Box,
  Card,
  CardContent,
  Chip,
  Divider,
  Paper,
  Stack,
  Typography,
} from '@mui/material'

import AdminPanelSettingsRoundedIcon from '@mui/icons-material/AdminPanelSettingsRounded'
import AssignmentRoundedIcon from '@mui/icons-material/AssignmentRounded'
import BusinessRoundedIcon from '@mui/icons-material/BusinessRounded'
import Inventory2RoundedIcon from '@mui/icons-material/Inventory2Rounded'
import SchemaRoundedIcon from '@mui/icons-material/SchemaRounded'
import AnalyticsRoundedIcon from '@mui/icons-material/AnalyticsRounded'
import SwapHorizRoundedIcon from '@mui/icons-material/SwapHorizRounded'

import {
  useNavigate,
} from 'react-router-dom'

import {
  useArtySession,
} from '../../auth/ArtySessionContext'

import {
  artyPermissions,
  hasPermission,
} from '../../auth/permissions'

import {
  workspaceAccessLabel,
  workspaceAccessSource,
} from '../../auth/workspacePresentation'

export default function SettingsPage() {
  const navigate =
    useNavigate()

  const {
    context,
    chooseWorkspace,
  } = useArtySession()

  const permissions =
    context?.permissions ?? []

  const canAdminister = hasPermission(permissions, artyPermissions.organizationManage)

  const sections = [
    {
      title:
        'Assessment administration',
      description:
        'Assessment creation, execution, workflow, and configuration.',
      path: '/assessments',
      enabled:
        hasPermission(
          permissions,
          artyPermissions.assessmentView,
        ),
      icon:
        <AssignmentRoundedIcon />,
    },
    {
      title:
        'Framework governance',
      description:
        'Framework versions, structure, publishing, and historical integrity.',
      path: '/frameworks',
      enabled:
        hasPermission(
          permissions,
          artyPermissions.frameworkView,
        ),
      icon:
        <SchemaRoundedIcon />,
    },
    {
      title:
        'Artifact definitions & evidence',
      description:
        'Artifact definitions, collection expectations, evidence, and lifecycle.',
      path: '/artifacts',
      enabled:
        hasPermission(
          permissions,
          artyPermissions.artifactView,
        ),
      icon:
        <Inventory2RoundedIcon />,
    },
    {
      title:
        'Reporting',
      description:
        'Assessment reporting and export authorization.',
      path: '/reports',
      enabled:
        hasPermission(
          permissions,
          artyPermissions.reportView,
        ),
      icon:
        <AnalyticsRoundedIcon />,
    },
  ]

  return (
    <Stack spacing={2.5}>
      <Stack
        direction={{
          xs: 'column',
          md: 'row',
        }}
        spacing={1.5}
        sx={{
          alignItems: {
            xs: 'flex-start',
            md: 'center',
          },
          justifyContent:
            'space-between',
        }}
      >
        <Box>
          <Typography variant="h4">
            Settings
          </Typography>

          <Typography
            color="text.secondary"
            sx={{ mt: 0.5 }}
          >
            Workspace administration and
            governed product configuration.
          </Typography>
        </Box>

        <ArtyActionButton intent="navigate"
          variant="outlined"
          startIcon={
            <SwapHorizRoundedIcon />
          }
          onClick={
            chooseWorkspace
          }
        >
          Switch workspace
        </ArtyActionButton>
      </Stack>

      <Card variant="outlined">
        <CardContent>
          <Stack
            direction={{
              xs: 'column',
              lg: 'row',
            }}
            spacing={2}
            divider={
              <Divider
                orientation="vertical"
                flexItem
              />
            }
          >
            <Box
              sx={{
                flex: 1,
                minWidth: 0,
              }}
            >
              <Stack
                direction="row"
                spacing={1.25}
                sx={{
                  alignItems: 'center',
                }}
              >
                <Box
                  sx={{
                    width: 40,
                    height: 40,
                    display: 'grid',
                    placeItems: 'center',
                    borderRadius: 2,
                    bgcolor:
                      'action.selected',
                    color:
                      'primary.main',
                  }}
                >
                  <BusinessRoundedIcon />
                </Box>

                <Box>
                  <Typography
                    variant="caption"
                    color="text.secondary"
                  >
                    TARGET ORGANIZATION
                  </Typography>

                  <Typography
                    variant="h6"
                  >
                    {context
                      ?.targetOrganizationName ??
                      'Unavailable'}
                  </Typography>
                </Box>
              </Stack>
            </Box>

            <Box
              sx={{
                flex: 1,
                minWidth: 0,
              }}
            >
              <Typography
                variant="caption"
                color="text.secondary"
              >
                ACTOR / ACCESS CONTEXT
              </Typography>

              <Typography
                variant="body2"
                sx={{
                  mt: 0.35,
                  fontWeight: 700,
                }}
              >
                {context
                  ?.actorOrganizationName ??
                  context
                    ?.targetOrganizationName ??
                  'Unavailable'}
              </Typography>

              {context && (
                <Typography
                  variant="caption"
                  color="text.secondary"
                >
                  {workspaceAccessSource(
                    context,
                  )}
                </Typography>
              )}
            </Box>

            <Box
              sx={{
                flex: 1,
                minWidth: 0,
              }}
            >
              <Typography
                variant="caption"
                color="text.secondary"
              >
                EFFECTIVE ROLE
              </Typography>

              <Stack
                direction="row"
                spacing={0.75}
                sx={{
                  mt: 0.5,
                  flexWrap: 'wrap',
                }}
              >
                <Chip
                  size="small"
                  label={
                    context?.role ??
                    'Unknown'
                  }
                />

                {context && (
                  <Chip
                    size="small"
                    variant="outlined"
                    label={workspaceAccessLabel(
                      context,
                    )}
                  />
                )}
              </Stack>
            </Box>
          </Stack>
        </CardContent>
      </Card>

      <WorkspaceSettingsDirectory />

      {canAdminister && (
      <Box>
        <Stack
          direction="row"
          spacing={1}
          sx={{
            alignItems: 'center',
            mb: 1.5,
          }}
        >
          <AdminPanelSettingsRoundedIcon
            color="primary"
          />

          <Typography variant="h6">
            Available administration
          </Typography>
        </Stack>

        <Box
          sx={{
            display: 'grid',
            gridTemplateColumns: {
              xs: '1fr',
              md:
                'repeat(2, minmax(0, 1fr))',
              xl:
                'repeat(4, minmax(0, 1fr))',
            },
            gap: 1.5,
          }}
        >
          {sections.filter(section => section.enabled).map(
            section => (
              <Paper
                key={section.title}
                variant="outlined"
                sx={{
                  p: 2,
                  display: 'flex',
                  flexDirection:
                    'column',
                  minHeight: 190,
                  opacity:
                    section.enabled
                      ? 1
                      : 0.62,
                }}
              >
                <Box
                  sx={{
                    width: 38,
                    height: 38,
                    display: 'grid',
                    placeItems:
                      'center',
                    borderRadius: 2,
                    bgcolor:
                      'action.selected',
                    color:
                      'primary.main',
                  }}
                >
                  {section.icon}
                </Box>

                <Typography
                  variant="h6"
                  sx={{ mt: 1.5 }}
                >
                  {section.title}
                </Typography>

                <Typography
                  variant="body2"
                  color="text.secondary"
                  sx={{
                    mt: 0.5,
                    flex: 1,
                  }}
                >
                  {section.description}
                </Typography>

                <ArtyActionButton intent="open"
                  size="small"
                  variant="outlined"
                  disabled={
                    !section.enabled
                  }
                  onClick={() =>
                    navigate(
                      section.path,
                    )
                  }
                  sx={{
                    mt: 1.5,
                    alignSelf:
                      'flex-start',
                  }}
                >
                  {section.enabled
                    ? 'Open'
                    : 'Not permitted'}
                </ArtyActionButton>
              </Paper>
            ),
          )}
        </Box>
      </Box>
      )}

      <Card variant="outlined">
        <CardContent>
          <Typography variant="h6">
            Permission model
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
            sx={{ mt: 0.5 }}
          >
            Navigation and administrative
            actions are derived from the
            effective permissions in the
            active Arty security context.
            Hidden or disabled controls do
            not replace server-side
            authorization.
          </Typography>

          <Typography
            variant="caption"
            color="text.secondary"
            sx={{
              display: 'block',
              mt: 1.5,
            }}
          >
            {
              permissions.length
            } effective permissions in
            this workspace context.
          </Typography>
        </CardContent>
      </Card>
    </Stack>
  )
}
