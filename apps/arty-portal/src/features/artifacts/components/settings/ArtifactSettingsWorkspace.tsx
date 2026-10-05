import {
  useState,
} from 'react'

import {
  Box,
  Divider,
  Stack,
  Tab,
  Tabs,
  Typography,
} from '@mui/material'

import ArtifactApplicabilitySettingsPanel from './ArtifactApplicabilitySettingsPanel'
import ArtifactTypeSettingsPanel from './ArtifactTypeSettingsPanel'

type Props = {
  initialTab?: 'types' | 'applicability'
  organizationId: string
  canManage: boolean
  actorOrganizationId?:
    string | null
}

type SettingsTab =
  | 'types'
  | 'applicability'

export default function ArtifactSettingsWorkspace(
  props: Props,
) {
  const [
    tab,
    setTab,
  ] =
    useState<SettingsTab>(
      props.initialTab ?? 'types',
    )

  return (
    <Stack spacing={2.5}>
      <div>
        <Typography
          variant="h5"
          sx={{
            fontWeight:
              800,
          }}
        >
          Artifact Settings
        </Typography>

        <Typography
          color="text.secondary"
        >
          Configure governed Artifact types and reusable applicability metadata for the active Organization.
        </Typography>
      </div>

      <Box>
        <Tabs
          value={tab}
          onChange={(
            _,
            value:
              SettingsTab,
          ) =>
            setTab(
              value,
            )
          }
          aria-label="Artifact settings"
        >
          <Tab
            value="types"
            label="Artifact Types"
          />

          <Tab
            value="applicability"
            label="Applicability"
          />
        </Tabs>

        <Divider />
      </Box>

      {tab ===
        'types' ? (
        <ArtifactTypeSettingsPanel
          organizationId={
            props.organizationId
          }
          canManage={
            props.canManage
          }
          actorOrganizationId={
            props.actorOrganizationId
          }
        />
      ) : (
        <ArtifactApplicabilitySettingsPanel
          organizationId={
            props.organizationId
          }
          canManage={
            props.canManage
          }
        />
      )}
    </Stack>
  )
}