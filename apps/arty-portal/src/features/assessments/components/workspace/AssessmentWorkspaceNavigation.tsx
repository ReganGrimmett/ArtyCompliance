import {
  Box,
  Tab,
  Tabs,
} from "@mui/material"

import {
  assessmentWorkspaceSections,
  type AssessmentWorkspaceSection,
} from "./AssessmentWorkspaceSection"


interface Props {
  value: AssessmentWorkspaceSection
  onChange: (
    value: AssessmentWorkspaceSection,
  ) => void
}


export function AssessmentWorkspaceNavigation({
  value,
  onChange,
}: Props) {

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

        {assessmentWorkspaceSections.map(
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