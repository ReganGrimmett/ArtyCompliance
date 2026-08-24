import {
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
} from "@mui/material"

import type {
  AssessmentExecutionNode,
} from "../../../../services/api/assessmentExecution"


interface Props {
  node: AssessmentExecutionNode
}


export default function AssessmentRequirementActivityPanel({
  node,
}: Props) {

  return (
    <Stack spacing={2}>

      <Typography
        variant="subtitle1"
        sx={{
          fontWeight: 700,
        }}
      >
        Activity History
      </Typography>


      <Card variant="outlined">
        <CardContent>

          <Stack spacing={2}>

            <Chip
              label="Audit timeline"
            />

            <Typography
              variant="body2"
              color="text.secondary"
            >
              Requirement actions, evidence changes, documentation updates, QA events, and determination history will appear here.
            </Typography>

            <Typography
              variant="caption"
              color="text.secondary"
            >
              Requirement: {node.code}
            </Typography>

          </Stack>

        </CardContent>
      </Card>

    </Stack>
  )
}
