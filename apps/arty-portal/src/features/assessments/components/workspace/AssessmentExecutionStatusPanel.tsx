import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


interface Props {
  lifecycle?: string
  qa?: string
  readiness?: number
}


export default function AssessmentExecutionStatusPanel({
  lifecycle = "Preparation",
  qa = "Pending",
  readiness = 68,
}: Props) {

  return (
    <Card
      variant="outlined"
    >
      <CardContent>

        <Stack spacing={1}>

          <Typography
            variant="h6"
            sx={{
              fontWeight: 700,
            }}
          >
            Assessment Execution
          </Typography>

          <Typography variant="body2">
            Lifecycle State:
            {" "}
            {lifecycle}
          </Typography>

          <Typography variant="body2">
            Readiness:
            {" "}
            {readiness}%
          </Typography>

          <Typography variant="body2">
            QA:
            {" "}
            {qa}
          </Typography>

          <Typography variant="body2">
            Evidence:
            86%
          </Typography>

          <Typography variant="body2">
            Closure:
            Not Ready
          </Typography>

        </Stack>

      </CardContent>
    </Card>
  )
}
