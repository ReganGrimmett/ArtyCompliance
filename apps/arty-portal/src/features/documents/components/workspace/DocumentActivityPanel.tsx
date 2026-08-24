import {
  Card,
  CardContent,
  Typography,
} from "@mui/material"


export default function DocumentActivityPanel(){

  return (
    <Card variant="outlined">

      <CardContent>

        <Typography
          sx={{ fontWeight: 700 }}
        >
          Activity History
        </Typography>

        <Typography
          color="text.secondary"
        >
          Document changes, reviews, and audit events.
        </Typography>

      </CardContent>

    </Card>
  )
}
