import {
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentDocumentVersionTimeline() {

  return (
    <Stack spacing={1}>

      <Typography
        variant="subtitle2"
        sx={{
          fontWeight: 700,
        }}
      >
        Version History
      </Typography>


      <Typography variant="body2">
        v1.0 — Current Draft
      </Typography>


      <Typography
        variant="body2"
        color="text.secondary"
      >
        v0.9 — Previous Approved Revision
      </Typography>


      <Typography
        variant="body2"
        color="text.secondary"
      >
        v0.8 — Archived Revision
      </Typography>


    </Stack>
  )
}
