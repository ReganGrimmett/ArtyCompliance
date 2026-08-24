import {
  Box,
  Tab,
  Tabs,
} from "@mui/material"

import {
  assessmentWorkspaceSections,
  type AssessmentWorkspaceSection,
} from "./AssessmentWorkspaceSection"


import {
  isAssessmentWorkspaceSectionAvailable,
} from "../../models/assessmentWorkspaceCapabilities"

import {
  createAssessmentWorkspacePermissionContext,
} from "../../models/assessmentWorkspacePermissionContext"

import {
  isAssessmentWorkspaceCapabilityAvailable,
} from "../../models/assessmentWorkspaceCapabilityModel"


interface Props {
  value: AssessmentWorkspaceSection
  onChange: (
    value: AssessmentWorkspaceSection,
  ) => void
  canViewWorkspace?: boolean
}


export function AssessmentWorkspaceNavigation({
  value,
  onChange,
  canViewWorkspace = false,
}: Props) {

  const permissionContext =
    createAssessmentWorkspacePermissionContext(
      {
        canViewWorkspace,
      },
    )

  const availableSections =
    assessmentWorkspaceSections.filter(
      section =>
        isAssessmentWorkspaceSectionAvailable(
          section.id,
        ) &&
        isAssessmentWorkspaceCapabilityAvailable(
          {
            section: section.id,
            canView: canViewWorkspace,
            permissionContext,
          },
        ),
    )

  return (
    <Box
      sx={{
        position: "sticky",
        top: 0,
        zIndex: 5,
        backgroundColor: "background.paper",
        borderBottom: "1px solid",
        borderColor: "divider",
      }}
    >

      <Tabs
        value={value}
        onChange={(_, next) =>
          onChange(next)
        }
        variant="scrollable"
        scrollButtons="auto"
        allowScrollButtonsMobile
        sx={{
          minHeight: 48,
        }}
      >

        {availableSections.map(
          section => (
            <Tab
              key={section.id}
              value={section.id}
              label={section.label}
              sx={{
                textTransform: "none",
                fontWeight:
                  value === section.id
                    ? 700
                    : 500,
                minWidth: 120,
              }}
            />
          ),
        )}

      </Tabs>

    </Box>
  )
}
