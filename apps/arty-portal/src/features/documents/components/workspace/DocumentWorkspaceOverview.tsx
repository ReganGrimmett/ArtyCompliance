import {
  Box,
  Card,
  CardContent,
  Typography,
} from "@mui/material"


export default function DocumentWorkspaceOverview() {

  return (
    <Box>

      <Card variant="outlined">

        <CardContent>

          <Typography
            sx={{ fontWeight: 700 }}
          >
            Document Overview
          </Typography>


          <Typography
            color="text.secondary"
          >
            Document metadata, compliance coverage, and relationships.
          </Typography>

        </CardContent>

      </Card>

    </Box>
  )
}
