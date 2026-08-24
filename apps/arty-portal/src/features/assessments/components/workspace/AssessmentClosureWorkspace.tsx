import {
  Stack,
  Typography,
} from "@mui/material"

import AssessmentClosureConfirmationPanel from "./AssessmentClosureConfirmationPanel"
import AssessmentClosureReadinessPanel from "./AssessmentClosureReadinessPanel"
import AssessmentClosureSnapshotPanel from "./AssessmentClosureSnapshotPanel"
import AssessmentClosureSummaryPanel from "./AssessmentClosureSummaryPanel"
import AssessmentClosureWorkflowPanel from "./AssessmentClosureWorkflowPanel"
import AssessmentImmutableSnapshotPanel from "./AssessmentImmutableSnapshotPanel"


interface Props {
  organizationId: string
  assessmentId: string
}


export default function AssessmentClosureWorkspace({
  organizationId,
  assessmentId,
}: Props) {

  void organizationId
  void assessmentId

  return (

    <Stack spacing={2}>

      <Typography
        variant="h6"
        sx={{
          fontWeight: 700,
        }}
      >
        Assessment Closure
      </Typography>

      <AssessmentClosureReadinessPanel />

      <AssessmentClosureSummaryPanel />

      <AssessmentClosureWorkflowPanel />

      <AssessmentClosureSnapshotPanel />

      <AssessmentImmutableSnapshotPanel />

      <AssessmentClosureConfirmationPanel />

    </Stack>

  )

}
