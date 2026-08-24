import {
  Card,
  CardContent,
  Grid,
  Typography,
} from "@mui/material"

interface Props {
  total: number
  active: number
  completion: number
}

export default function AssessmentPortfolioDashboard({
  total,
  active,
  completion,
}: Props) {

  return (
    <Grid container spacing={2}>

      <Grid size={{xs:12,md:4}}>
        <Card>
          <CardContent>
            <Typography>Total Assessments</Typography>
            <Typography variant="h5">
              {total}
            </Typography>
          </CardContent>
        </Card>
      </Grid>

      <Grid size={{xs:12,md:4}}>
        <Card>
          <CardContent>
            <Typography>Active</Typography>
            <Typography variant="h5">
              {active}
            </Typography>
          </CardContent>
        </Card>
      </Grid>

      <Grid size={{xs:12,md:4}}>
        <Card>
          <CardContent>
            <Typography>Completion</Typography>
            <Typography variant="h5">
              {completion}%
            </Typography>
          </CardContent>
        </Card>
      </Grid>

    </Grid>
  )
}
