import {
  Card,
  CardContent,
  Divider,
  Stack,
  Typography,
} from "@mui/material"

import type {
  AssessmentExecutionNode,
} from "../../../../services/api/assessmentExecution"

interface Props {
  node: AssessmentExecutionNode | null
}

export default function AssessmentRequirementDetailPanel({
  node,
}: Props) {
  if (!node) {
    return (
      <Card>
        <CardContent>
          <Typography
            color="text.secondary"
          >
            Select a requirement or objective to view details.
          </Typography>
        </CardContent>
      </Card>
    )
  }

  return (
    <Card>
      <CardContent>
        <Stack spacing={2}>

          <Typography
            variant="h6"
            sx={{
              fontWeight: 700,
            }}
          >
            {node.code} {node.title}
          </Typography>

          <Divider />

          <Stack spacing={1}>

            <Typography variant="body2">
              Type: {node.canonicalType}
            </Typography>

            <Typography variant="body2">
              Workflow State: {node.workflowState}
            </Typography>

            <Typography variant="body2">
              Evaluation State: {node.evaluationState}
            </Typography>

            <Typography variant="body2">
              Determination: {node.determination ?? "Not determined"}
            </Typography>

            <Typography variant="body2">
              Evidence:
              {" "}
              {node.collectedEvidenceCount}
              /
              {node.evidenceRequirementCount}
            </Typography>

            <Typography variant="body2">
              Findings: {node.findingCount}
            </Typography>

            <Typography variant="body2">
              Work Items: {node.workItemCount}
            </Typography>

          </Stack>

        </Stack>
      </CardContent>
    </Card>
  )
}