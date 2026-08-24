import {
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentDocumentRelationships() {

  return (
    <Stack spacing={1}>

      <Typography
        variant="subtitle2"
        sx={{
          fontWeight: 700,
        }}
      >
        Relationships
      </Typography>


      <Typography variant="body2">
        Requirements
      </Typography>

      <Typography
        variant="body2"
        color="text.secondary"
      >
        AC.L2-3.1.1
      </Typography>


      <Typography variant="body2">
        Evidence
      </Typography>

      <Typography
        variant="body2"
        color="text.secondary"
      >
        Linked evidence artifacts
      </Typography>


      <Typography variant="body2">
        SSP Sections
      </Typography>

      <Typography
        variant="body2"
        color="text.secondary"
      >
        Access Control
      </Typography>


    </Stack>
  )
}
