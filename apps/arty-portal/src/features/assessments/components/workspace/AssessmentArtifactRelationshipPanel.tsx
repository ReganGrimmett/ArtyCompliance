import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentArtifactRelationshipPanel() {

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
            Artifact Relationships
          </Typography>


          <Typography variant="body2">
            Firewall Configuration
          </Typography>


          <Typography variant="body2">
            Source: Organization Upload
          </Typography>


          <Typography variant="body2">
            Mapping: AC.L2-3.1.1
          </Typography>


          <Typography variant="body2">
            Validation: Passed
          </Typography>


        </Stack>

      </CardContent>

    </Card>
  )
}
