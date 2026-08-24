import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"

import type {
  AssessmentExecutionNode,
} from "../../../../services/api/assessmentExecution"


interface Props {
  node?: AssessmentExecutionNode | null
}


export default function AssessmentFindingDetailPanel({
  node,
}: Props) {

  return (
    <Card
      variant="outlined"
    >

      <CardContent>

        <Stack spacing={1}>

          <Typography
            variant="subtitle1"
            sx={{
              fontWeight: 700,
            }}
          >
            Finding Details
          </Typography>


          <Typography variant="body2">
            Requirement:
            {" "}
            {node?.code ?? "Assessment Requirement"}
          </Typography>


          <Typography variant="body2">
            Owner: Organization Security Team
          </Typography>


          <Typography variant="body2">
            Status: Open
          </Typography>


          <Typography variant="body2">
            Due Date: 09/30/2026
          </Typography>


        </Stack>

      </CardContent>

    </Card>
  )
}
