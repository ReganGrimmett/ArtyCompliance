import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"

import type {
  AssessmentWorkflowTransition,
} from "../../../../services/api/assessmentWorkflow"


interface Props {
  history: AssessmentWorkflowTransition[]
}


export default function AssessmentQAHistoryPanel({
  history,
}: Props) {

  return (

    <Card variant="outlined">

      <CardContent>

        <Stack spacing={1}>

          <Typography
            variant="subtitle1"
            sx={{
              fontWeight: 700,
            }}
          >
            QA History
          </Typography>


          {
            history.length === 0 &&
            <Typography
              color="text.secondary"
            >
              No QA workflow history available.
            </Typography>
          }


          {
            history.map(
              (item, index) => (

                <Typography
                  key={index}
                  variant="body2"
                >
                  {item.transitionType}
                </Typography>

              ),
            )
          }


        </Stack>

      </CardContent>

    </Card>

  )

}

