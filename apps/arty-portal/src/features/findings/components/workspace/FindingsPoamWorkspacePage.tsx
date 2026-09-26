import {
  Alert,
  Paper,
  Stack,
  Tab,
  Tabs,
} from '@mui/material'

import {
  useSearchParams,
} from 'react-router-dom'

import {
  artyPermissions,
} from '../../../../auth/permissions'

import {
  useComplianceWorkspace,
} from '../../../compliance/context/ComplianceOperationsWorkspaceContext'

import POAMWorkspaceExperience
  from '../../../poam/components/workspace/POAMWorkspaceExperience'

import FindingWorkspaceExperience
  from './FindingWorkspaceExperience'

type WorkspaceView =
  | 'findings'
  | 'poam'

export default function
FindingsPoamWorkspacePage() {
  const runtime =
    useComplianceWorkspace()

  const [
    searchParams,
    setSearchParams,
  ] =
    useSearchParams()

  const permissions =
    runtime.scope
      ?.permissions ??
    []

  const canWorkspace =
    permissions.includes(
      artyPermissions
        .complianceWorkspaceView,
    )

  const canFindings =
    canWorkspace &&
    permissions.includes(
      artyPermissions
        .findingView,
    )

  const canPoam =
    canWorkspace &&
    permissions.includes(
      artyPermissions
        .poamView,
    )

  const requested:
  WorkspaceView =
    searchParams.get(
      'view',
    ) ===
    'poam'
      ? 'poam'
      : 'findings'

  const active:
  WorkspaceView =
    requested ===
      'poam' &&
    canPoam
      ? 'poam'
      : canFindings
        ? 'findings'
        : 'poam'

  const selectView =
    (
      view:
        WorkspaceView,
    ) => {
      const next =
        new URLSearchParams(
          searchParams,
        )

      next.set(
        'view',
        view,
      )

      setSearchParams(
        next,
        {
          replace:
            true,
        },
      )
    }

  if (!runtime.scope) {
    return (
      <Alert
        severity="warning"
      >
        Findings / POA&M requires an authorized Compliance Operations target.
      </Alert>
    )
  }

  if (
    !canFindings &&
    !canPoam
  ) {
    return (
      <Alert
        severity="info"
      >
        You do not have permission to view Findings or POA&M for this target.
      </Alert>
    )
  }

  return (
    <Stack
      spacing={2}
    >
      <Paper
        variant="outlined"
        sx={{
          px:
            1,
          overflowX:
            'auto',
        }}
      >
        <Tabs
          value={
            active
          }
          onChange={
            (
              _event,
              value:
                WorkspaceView,
            ) =>
              selectView(
                value,
              )
          }
          aria-label="Findings and POA&M workspace views"
        >
          {canFindings && (
            <Tab
              value="findings"
              label="Findings"
            />
          )}

          {canPoam && (
            <Tab
              value="poam"
              label="POA&M"
            />
          )}
        </Tabs>
      </Paper>

      {active ===
        'findings' &&
        canFindings && (
        <FindingWorkspaceExperience />
      )}

      {active ===
        'poam' &&
        canPoam && (
        <POAMWorkspaceExperience />
      )}
    </Stack>
  )
}
