import {
  Tabs,
  Tab,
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
    <Tabs
      value={value}
      onChange={(_, next) =>
        onChange(next)
      }
      variant="scrollable"
      scrollButtons="auto"
    >
      {assessmentWorkspaceSections.map(
        section => (
          <Tab
            key={section.id}
            value={section.id}
            label={section.label}
          />
        ),
      )}
    </Tabs>
  )
}