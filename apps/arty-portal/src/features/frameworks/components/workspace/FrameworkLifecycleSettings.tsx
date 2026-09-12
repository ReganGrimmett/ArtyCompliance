import {
  useState,
} from 'react'

import ArchiveOutlinedIcon from '@mui/icons-material/ArchiveOutlined'
import RestoreRoundedIcon from '@mui/icons-material/RestoreRounded'

import {
  Alert,
  Button,
  Card,
  CardContent,
  Chip,
  Divider,
  Stack,
  Typography,
} from '@mui/material'

import {
  archiveFramework,
  unarchiveFramework,
  type FrameworkDetail,
} from '../../../../services/api/frameworks'

import FrameworkDeletionPanel from './drilldown/FrameworkDeletionPanel'

type Props = {
  organizationId: string
  framework: FrameworkDetail
  canAdminister: boolean
  onDeleted: () => void
  onLifecycleChanged:
    (framework: FrameworkDetail) => void
}

function errorMessage(
  error: unknown,
) {
  if (
    typeof error ===
      'object' &&
    error !==
      null &&
    'response' in error
  ) {
    const response =
      (
        error as {
          response?: {
            data?: {
              error?: string
              detail?: string
              title?: string
            }
          }
        }
      ).response

    return (
      response?.data?.error ??
      response?.data?.detail ??
      response?.data?.title ??
      'The Framework lifecycle operation failed.'
    )
  }

  if (
    error instanceof Error
  ) {
    return error.message
  }

  return 'The Framework lifecycle operation failed.'
}

export default function FrameworkLifecycleSettings(
  {
    organizationId,
    framework,
    canAdminister,
    onDeleted,
    onLifecycleChanged,
  }: Props,
) {
  const [
    busy,
    setBusy,
  ] =
    useState(false)

  const [
    error,
    setError,
  ] =
    useState<
      string |
      null
    >(null)

  const [
    notice,
    setNotice,
  ] =
    useState<
      string |
      null
    >(null)

  const organizationConfiguration =
    framework.layer ===
    'OrganizationConfiguration'

  async function changeArchiveState() {
    if (
      !canAdminister ||
      busy
    ) {
      return
    }

    setBusy(
      true,
    )

    setError(
      null,
    )

    setNotice(
      null,
    )

    try {
      const updated =
        framework.isArchived
          ? await unarchiveFramework(
              organizationId,
              framework.id,
              framework.concurrencyToken,
            )
          : await archiveFramework(
              organizationId,
              framework.id,
              framework.concurrencyToken,
            )

      setNotice(
        updated.isArchived
          ? 'Framework archived.'
          : 'Framework unarchived.',
      )

      onLifecycleChanged(
        updated,
      )
    }
    catch (caught) {
      setError(
        errorMessage(
          caught,
        ),
      )
    }
    finally {
      setBusy(
        false,
      )
    }
  }

  if (
    !organizationConfiguration
  ) {
    return (
      <Card
        variant="outlined"
        data-testid="arty-managed-framework-settings"
      >
        <CardContent>
          <Stack spacing={1.5}>
            <Typography
              variant="h6"
              sx={{
                fontWeight:
                  800,
              }}
            >
              Arty-managed Framework
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
            >
              This Framework is governed centrally by Arty.
              Tenant-level authoring, archive, unarchive, permanent
              deletion, and lifecycle mutation are not available here.
            </Typography>

            <Alert
              severity="info"
              variant="outlined"
            >
              Framework content and version history remain available
              through Overview, Hierarchy, Relationships, Usage, and
              Versions. Settings are read-only for this managed Framework.
            </Alert>
          </Stack>
        </CardContent>
      </Card>
    )
  }

  if (!canAdminister) {
    return (
      <Alert
        severity="info"
        variant="outlined"
        data-testid="organization-framework-read-only-settings"
      >
        This organization/provider-authored Framework is read-only in
        the current security context. Framework Manage permission and
        the owning authoring organization context are required to
        change its lifecycle.
      </Alert>
    )
  }

  return (
    <Stack
      spacing={2}
      data-testid="organization-framework-settings"
    >
      {error && (
        <Alert
          severity="error"
          onClose={() =>
            setError(
              null,
            )
          }
        >
          {error}
        </Alert>
      )}

      {notice && (
        <Alert
          severity="success"
          onClose={() =>
            setNotice(
              null,
            )
          }
        >
          {notice}
        </Alert>
      )}

      <Card variant="outlined">
        <CardContent>
          <Stack spacing={2}>
            <Stack
              direction={{
                xs:
                  'column',
                sm:
                  'row',
              }}
              spacing={1}
              sx={{
                justifyContent:
                  'space-between',
                alignItems: {
                  sm:
                    'center',
                },
              }}
            >
              <Stack spacing={0.5}>
                <Typography
                  variant="h6"
                  sx={{
                    fontWeight:
                      800,
                  }}
                >
                  Framework lifecycle
                </Typography>

                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  Govern the lifecycle of this organization/provider-owned Framework.
                </Typography>
              </Stack>

              <Chip
                label={
                  framework.isArchived
                    ? 'Archived'
                    : 'Active'
                }
                color={
                  framework.isArchived
                    ? 'default'
                    : 'success'
                }
              />
            </Stack>

            <Divider />

            <Stack
              direction={{
                xs:
                  'column',
                md:
                  'row',
              }}
              spacing={2}
              useFlexGap
              sx={{
                flexWrap:
                  'wrap',
              }}
            >
              <Stack spacing={0.25}>
                <Typography
                  variant="caption"
                  color="text.secondary"
                >
                  Framework code
                </Typography>

                <Typography variant="body2">
                  {framework.code}
                </Typography>
              </Stack>

              <Stack spacing={0.25}>
                <Typography
                  variant="caption"
                  color="text.secondary"
                >
                  Ownership layer
                </Typography>

                <Typography variant="body2">
                  {framework.layer}
                </Typography>
              </Stack>

              <Stack spacing={0.25}>
                <Typography
                  variant="caption"
                  color="text.secondary"
                >
                  Origin organization
                </Typography>

                <Typography variant="body2">
                  {framework.originOrganizationId}
                </Typography>
              </Stack>
            </Stack>

            <Stack
              direction="row"
              spacing={1}
              useFlexGap
              sx={{
                flexWrap:
                  'wrap',
              }}
            >
              <Button
                variant="outlined"
                color={
                  framework.isArchived
                    ? 'primary'
                    : 'warning'
                }
                startIcon={
                  framework.isArchived
                    ? (
                      <RestoreRoundedIcon />
                    )
                    : (
                      <ArchiveOutlinedIcon />
                    )
                }
                disabled={busy}
                data-testid="framework-archive-toggle"
                onClick={() =>
                  void changeArchiveState()
                }
              >
                {framework.isArchived
                  ? 'Unarchive Framework'
                  : 'Archive Framework'}
              </Button>
            </Stack>
          </Stack>
        </CardContent>
      </Card>

      <FrameworkDeletionPanel
        organizationId={
          organizationId
        }
        framework={
          framework
        }
        onDeleted={
          onDeleted
        }
      />
    </Stack>
  )
}