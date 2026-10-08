import {
  Alert,
  Box,
  Breadcrumbs,
  Link,
  Stack,
  Typography,
} from '@mui/material'

import {
  useNavigate,
} from 'react-router-dom'

import {
  useArtySession,
} from '../../../../auth/ArtySessionContext'

import {
  artyPermissions,
} from '../../../../auth/permissions'

import {
  buildArtifactWorkspaceRoute,
} from '../../models/artifactWorkspaceRouteModel'

import OrganizationArtifactCreationWizard from './creation/OrganizationArtifactCreationWizard'

export default function ArtifactCreationPage() {
  const navigate =
    useNavigate()

  const {
    context,
  } =
    useArtySession()

  const organizationId =
    context?.targetOrganizationId ??
    ''

  return (
    <Box
      sx={{
        width:
          '100%',

        maxWidth:
          1600,

        mx:
          'auto',

        px: {
          xs:
            2,
          md:
            3,
        },

        py:
          3,
      }}
    >
      <Stack spacing={2.5}>
        <Breadcrumbs>
          <Link
            component="button"
            underline="hover"
            color="inherit"
            onClick={() =>
              navigate(
                '/artifacts',
              )
            }
          >
            Artifacts
          </Link>

          <Typography
            color="text.primary"
          >
            Create Organization Artifact
          </Typography>
        </Breadcrumbs>

        <div>
          <Typography
            variant="h4"
            sx={{
              fontWeight:
                800,
            }}
          >
            Create Organization Artifact
          </Typography>

          <Typography
            color="text.secondary"
            sx={{
              mt:
                0.5,
              maxWidth:
                900,
            }}
          >
            Create one canonical Organization-owned Artifact with Objective mappings, applicability, and collection configuration.
          </Typography>
        </div>

        {!organizationId ? (
          <Alert severity="error">
            No target Organization context is available. Artifact creation is disabled.
          </Alert>
        ) : (
          <OrganizationArtifactCreationWizard
            organizationId={
              organizationId
            }
            canViewAuthenticationSources={
              Boolean(
                context?.permissions.includes(
                  artyPermissions.artimationConnectionView,
                ),
              )
            }
            canCreateAuthenticationSources={
              Boolean(
                context?.permissions.includes(
                  artyPermissions.artimationConnectionCreate,
                ),
              )
            }
            onCancel={() =>
              navigate(
                '/artifacts',
              )
            }
            onCreated={
              artifactId =>
                navigate(
                  buildArtifactWorkspaceRoute(
                    artifactId,
                  ),
                )
            }
          />
        )}
      </Stack>
    </Box>
  )
}
