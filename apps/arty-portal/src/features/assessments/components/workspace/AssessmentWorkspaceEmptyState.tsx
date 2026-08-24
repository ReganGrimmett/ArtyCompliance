import {
  Stack,
  Typography,
} from "@mui/material"


interface Props {
  title: string
  description: string
}


export default function AssessmentWorkspaceEmptyState({
  title,
  description,
}: Props) {

  return (
    <Stack spacing={1}>

      <Typography
        variant="subtitle2"
        sx={{
          fontWeight: 700,
        }}
      >
        {title}
      </Typography>


      <Typography
        variant="body2"
        color="text.secondary"
      >
        {description}
      </Typography>


    </Stack>
  )
}
