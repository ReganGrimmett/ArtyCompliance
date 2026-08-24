import {
  Card,
  CardContent,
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
      <Card variant="outlined">
        <CardContent>
          <Typography color="text.secondary">
            Select a requirement to view assessment details.
          </Typography>
        </CardContent>
      </Card>
    )

  }


  return (
    <Card variant="outlined">

      <CardContent>

        <Typography
          variant="h6"
          sx={{
            fontWeight: 700,
          }}
        >
          {node.code} {node.title}
        </Typography>


        <Typography variant="body2">
          Evaluation:
          {" "}
          {node.evaluationState}
        </Typography>


        <Typography variant="body2">
          Determination:
          {" "}
          {node.determination ?? "Pending"}
        </Typography>


        <Typography variant="body2">
          Evidence:
          {" "}
          {node.collectedEvidenceCount}
          /
          {node.evidenceRequirementCount}
        </Typography>


      </CardContent>

    </Card>
  )
}
