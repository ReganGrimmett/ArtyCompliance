import {
  useCallback,
  useEffect,
  useState,
} from 'react'

import ArrowBackRoundedIcon from '@mui/icons-material/ArrowBackRounded'
import EditRoundedIcon from '@mui/icons-material/EditRounded'

import {
  Alert,
  Box,
  Breadcrumbs,
  Button,
  Card,
  CardContent,
  CircularProgress,
  Link,
  Stack,
  Typography,
} from '@mui/material'

import {
  useNavigate,
  useParams,
} from 'react-router-dom'

import {
  useArtySession,
} from '../../../../auth/ArtySessionContext'

import {
  getOrganizationArtifact,
} from '../../../../services/api/organizationArtifacts'

import type {
  OrganizationArtifactDetail,
} from '../../../../services/api/organizationArtifacts'

import {
  buildArtifactWorkspaceRoute,
} from '../../models/artifactWorkspaceRouteModel'

import OrganizationArtifactEditForm from './OrganizationArtifactEditForm'

export default function ArtifactEditPage() {
  const navigate =
    useNavigate()

  const {
    artifactId = '',
  } =
    useParams<{
      artifactId: string
    }>()

  const {
    context,
  } =
    useArtySession()

  const organizationId =
    context
      ?.targetOrganizationId ??
    ''

  const [
    detail,
    setDetail,
  ] =
    useState<
      OrganizationArtifactDetail |
      null
    >(null)

  const [
    loading,
    setLoading,
  ] =
    useState(false)

  const [
    error,
    setError,
  ] =
    useState<
      string | null
    >(null)

  const load =
    useCallback(
      async () => {
        if (
          !organizationId ||
          !artifactId
        ) {
          setDetail(
            null,
          )

          setError(
            'A valid target Organization and Artifact are required.',
          )

          return
        }

        setLoading(
          true,
        )

        setError(
          null,
        )

        try {
          const value =
            await getOrganizationArtifact(
              organizationId,
              artifactId,
            )

          setDetail(
            value,
          )
        } catch (caught) {
          setDetail(
            null,
          )

          setError(
            caught instanceof
              Error
              ? caught.message
              : 'Unable to load the Organization Artifact.',
          )
        } finally {
          setLoading(
            false,
          )
        }
      },
      [
        artifactId,
        organizationId,
      ],
    )

  useEffect(
    () => {
      const timer =
        window.setTimeout(
          () => {
            void load()
          },
          0,
        )

      return () =>
        window.clearTimeout(
          timer,
        )
    },
    [
      load,
    ],
  )

  const artifact =
    detail?.artifact

  function returnToArtifact() {
    if (!artifactId) {
      navigate(
        '/artifacts',
      )

      return
    }

    navigate(
      buildArtifactWorkspaceRoute(
        artifactId,
        'details',
      ),
    )
  }

  return (
    <Box
      sx={{
        width:
          '100%',
        maxWidth:
          1400,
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
        <Stack
          direction={{
            xs:
              'column',
            md:
              'row',
          }}
          spacing={1.5}
          sx={{
            alignItems: {
              xs:
                'stretch',
              md:
                'center',
            },
            justifyContent:
              'space-between',
          }}
        >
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

            <Link
              component="button"
              underline="hover"
              color="inherit"
              onClick={
                returnToArtifact
              }
            >
              {
                artifact?.name ??
                'Artifact'
              }
            </Link>

            <Typography
              color="text.primary"
            >
              Edit
            </Typography>
          </Breadcrumbs>

          <Button
            variant="outlined"
            startIcon={
              <ArrowBackRoundedIcon />
            }
            onClick={
              returnToArtifact
            }
          >
            Back to Artifact
          </Button>
        </Stack>

        <Stack
          direction="row"
          spacing={1.25}
          sx={{
            alignItems:
              'center',
          }}
        >
          <EditRoundedIcon
            color="primary"
          />

          <Box>
            <Typography
              variant="h4"
              sx={{
                fontWeight:
                  800,
              }}
            >
              Edit Artifact
            </Typography>

            <Typography
              color="text.secondary"
            >
              Update the canonical Organization Artifact configuration.
            </Typography>
          </Box>
        </Stack>

        {loading &&
          !detail && (
          <Stack
            direction="row"
            spacing={1.25}
            sx={{
              alignItems:
                'center',
              justifyContent:
                'center',
              py:
                6,
            }}
          >
            <CircularProgress
              size={22}
            />

            <Typography
              color="text.secondary"
            >
              Loading Organization Artifact...
            </Typography>
          </Stack>
        )}

        {error && (
          <Alert severity="error">
            {error}
          </Alert>
        )}

        {artifact?.isArchived && (
          <Alert
            severity="warning"
            variant="outlined"
          >
            Archived Artifacts are read-only. Restore this Artifact before changing its configuration.
          </Alert>
        )}

        {detail &&
          artifact &&
          !artifact.isArchived &&
          !artifact.isDeleted && (
          <Card variant="outlined">
            <CardContent
              sx={{
                p: {
                  xs:
                    2,
                  md:
                    3,
                },
                '&:last-child': {
                  pb: {
                    xs:
                      2,
                    md:
                      3,
                  },
                },
              }}
            >
              <OrganizationArtifactEditForm
                key={
                  artifact.concurrencyToken
                }
                organizationId={
                  organizationId
                }
                detail={detail}
                onCancel={
                  returnToArtifact
                }
                onSaved={
                  value =>
                    navigate(
                      buildArtifactWorkspaceRoute(
                        value.artifact
                          .artifactId,
                        'details',
                      ),
                      {
                        replace:
                          true,
                      },
                    )
                }
              />
            </CardContent>
          </Card>
        )}
      </Stack>
    </Box>
  )
}
