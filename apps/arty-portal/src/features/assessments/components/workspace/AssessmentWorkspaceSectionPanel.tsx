import {
  Card,
  CardContent,
  Typography,
} from "@mui/material"

import type {
  AssessmentWorkspaceSection,
} from "./AssessmentWorkspaceSection"

interface Props {
  section: AssessmentWorkspaceSection
}

const titles: Record<
  AssessmentWorkspaceSection,
  string
> = {
  overview: "Assessment Overview",
  requirements: "Requirements",
  documents: "Governed Documents",
  ssp: "System Security Plan",
  evidence: "Artifacts and Evidence",
  findings: "Findings and POA&M",
  tasks: "Tasks and Work Items",
  history: "Assessment History",
}

export default function AssessmentWorkspaceSectionPanel({
  section,
}: Props) {
  return (
    <Card>
      <CardContent>
        <Typography
          variant="h6"
          sx={{
            fontWeight: 700,
            mb: 1,
          }}
        >
          {titles[section]}
        </Typography>

        <Typography color="text.secondary">
          This workspace area is connected to the assessment workflow and backend services.
        </Typography>
      </CardContent>
    </Card>
  )
}