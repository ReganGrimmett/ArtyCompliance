import {
  CircularProgress,
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentWorkspaceLoadingState() {

  return (
    <Stack
      spacing={2}
      sx={{
        alignItems: "center",
      }}
    >

      <CircularProgress size={28} />


      <Typography
        variant="body2"
        color="text.secondary"
      >
        Loading assessment workspace...
      </Typography>


    </Stack>
  )
}
