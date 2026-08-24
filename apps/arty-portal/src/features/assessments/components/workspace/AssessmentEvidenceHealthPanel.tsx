import {
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentEvidenceHealthPanel() {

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
            Evidence Health
          </Typography>


          <Typography variant="body2">
            Coverage: 78%
          </Typography>


          <Typography variant="body2">
            Collected: 142 / 182
          </Typography>


          <Typography variant="body2">
            Missing Evidence: 40
          </Typography>


          <Chip
            size="small"
            label="Needs Attention"
          />


        </Stack>

      </CardContent>

    </Card>
  )
}