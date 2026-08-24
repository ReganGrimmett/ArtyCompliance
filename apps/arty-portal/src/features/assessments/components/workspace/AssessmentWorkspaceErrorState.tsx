import {
  Stack,
  Typography,
} from "@mui/material"


interface Props {
  message?: string
}


export default function AssessmentWorkspaceErrorState({
  message = "Unable to load assessment workspace.",
}: Props) {

  return (
    <Stack spacing={1}>

      <Typography
        variant="subtitle2"
        sx={{
          fontWeight: 700,
        }}
      >
        Workspace Error
      </Typography>


      <Typography
        variant="body2"
        color="text.secondary"
      >
        {message}
      </Typography>


    </Stack>
  )
}
