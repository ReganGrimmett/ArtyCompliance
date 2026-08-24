import {
  Card,
  CardContent,
  Typography,
} from "@mui/material"


export default function DocumentVersionPanel(){

  return (
    <Card variant="outlined">

      <CardContent>

        <Typography
          sx={{ fontWeight: 700 }}
        >
          Version History
        </Typography>

        <Typography
          color="text.secondary"
        >
          Historical document versions and change tracking.
        </Typography>

      </CardContent>

    </Card>
  )
}
