import {
  Card,
  CardContent,
  Typography,
} from "@mui/material"


export default function DocumentRelationshipsPanel(){

  return (
    <Card variant="outlined">

      <CardContent>

        <Typography
          sx={{ fontWeight: 700 }}
        >
          Compliance Relationships
        </Typography>

        <Typography
          color="text.secondary"
        >
          Linked frameworks, requirements, assessments, artifacts, and evidence.
        </Typography>

      </CardContent>

    </Card>
  )
}
