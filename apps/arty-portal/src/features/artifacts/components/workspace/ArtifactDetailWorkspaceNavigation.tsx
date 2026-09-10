import {
  Box,
  Paper,
  Tab,
  Tabs,
  Typography,
} from '@mui/material'

import type {
  ArtifactWorkspaceTab,
} from '../../models/artifactWorkspaceRouteModel'

type Props = {
  activeTab:
    ArtifactWorkspaceTab

  tabs:
    readonly ArtifactWorkspaceTab[]

  getTabLabel:
    (
      tab:
        ArtifactWorkspaceTab,
    ) => string

  onTabChange:
    (
      tab:
        ArtifactWorkspaceTab,
    ) => void
}

export default function ArtifactDetailWorkspaceNavigation(
  props: Props,
) {
  return (
    <Paper
      component="nav"
      aria-label="Artifact workspace sections"
      data-testid="artifact-detail-workspace-navigation"
      variant="outlined"
      sx={{
        borderRadius:
          3,
        overflow:
          'hidden',
      }}
    >
      <Box
        sx={{
          px: {
            xs:
              1.5,
            md:
              2,
          },
          pt:
            1.25,
        }}
      >
        <Typography
          variant="overline"
          color="text.secondary"
          sx={{
            fontWeight:
              800,
            letterSpacing:
              '0.06em',
          }}
        >
          Artifact Workspace
        </Typography>
      </Box>

      <Tabs
        value={
          props.activeTab
        }
        onChange={(
          _,
          value:
            ArtifactWorkspaceTab,
        ) =>
          props.onTabChange(
            value,
          )
        }
        aria-label="Artifact workspace navigation"
        variant="scrollable"
        scrollButtons="auto"
        allowScrollButtonsMobile
        sx={{
          minHeight:
            52,
          px: {
            xs:
              0.5,
            md:
              1,
          },
          '& .MuiTabs-flexContainer': {
            gap:
              0.25,
          },
          '& .MuiTab-root': {
            minHeight:
              52,
            minWidth:
              'auto',
            px: {
              xs:
                1.5,
              md:
                2,
            },
            py:
              1.25,
            textTransform:
              'none',
            fontSize:
              '0.875rem',
            fontWeight:
              700,
            whiteSpace:
              'nowrap',
          },
          '& .MuiTab-root.Mui-focusVisible': {
            outline:
              '2px solid',
            outlineColor:
              'primary.main',
            outlineOffset:
              '-2px',
          },
          '& .MuiTab-root.Mui-selected': {
            fontWeight:
              850,
          },
          '& .MuiTabs-indicator': {
            height:
              3,
            borderRadius:
              '3px 3px 0 0',
          },
        }}
      >
        {
          props.tabs.map(
            tab => (
              <Tab
                key={
                  tab
                }
                value={
                  tab
                }
                aria-current={
                  props.activeTab ===
                  tab
                    ? 'page'
                    : undefined
                }
                label={
                  props
                    .getTabLabel(
                      tab,
                    )
                }
                aria-label={
                  props
                    .getTabLabel(
                      tab,
                    )
                }
              />
            ),
          )
        }
      </Tabs>
    </Paper>
  )
}
