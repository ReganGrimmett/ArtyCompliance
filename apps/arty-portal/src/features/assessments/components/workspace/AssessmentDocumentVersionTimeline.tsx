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
        v1.0 Ã¢â‚¬â€ Current Draft
      </Typography>


      <Typography
        variant="body2"
        color="text.secondary"
      >
        v0.9 Ã¢â‚¬â€ Previous Approved Revision
      </Typography>


      <Typography
        variant="body2"
        color="text.secondary"
      >
        v0.8 Ã¢â‚¬â€ Archived Revision
      </Typography>


    </Stack>
  )
}
