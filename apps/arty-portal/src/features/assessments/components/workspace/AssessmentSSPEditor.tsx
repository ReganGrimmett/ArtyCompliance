import {
  Card,
  CardContent,
  TextField,
  Typography,
} from "@mui/material"


interface Props {
  sectionTitle: string
}


export default function AssessmentSSPEditor({
  sectionTitle,
}: Props) {

  return (
    <Card
      variant="outlined"
    >

      <CardContent>

        <Typography
          variant="subtitle1"
          sx={{
            fontWeight: 700,
            mb: 2,
          }}
        >
          {sectionTitle}
        </Typography>


        <TextField
          fullWidth
          multiline
          minRows={8}
          placeholder="Enter organization implementation statement..."
        />


        <Typography
          variant="body2"
          color="text.secondary"
          sx={{
            mt: 1,
          }}
        >
          Draft changes are tracked through SSP version history.
        </Typography>


      </CardContent>

    </Card>
  )
}
