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


export default function AssessmentWorkspaceSectionPanel({
  section,
}: Props) {

  return (
    <Card
      variant="outlined"
    >
      <CardContent>

        <Typography
          variant="h6"
          sx={{
            fontWeight: 700,
          }}
        >
          {section}
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
          sx={{
            mt: 1,
          }}
        >
          This workspace capability is being prepared for the assessment execution workflow.
        </Typography>

      </CardContent>
    </Card>
  )
}
