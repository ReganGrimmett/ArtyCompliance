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
        v1.0 ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â Current Draft
      </Typography>


      <Typography
        variant="body2"
        color="text.secondary"
      >
        v0.9 ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â Previous Approved Revision
      </Typography>


      <Typography
        variant="body2"
        color="text.secondary"
      >
        v0.8 ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â Archived Revision
      </Typography>


    </Stack>
  )
}
