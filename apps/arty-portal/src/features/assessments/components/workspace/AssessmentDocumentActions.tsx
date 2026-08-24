import {
  Button,
  Stack,
} from "@mui/material"


export default function AssessmentDocumentActions() {

  return (
    <Stack
      direction="row"
      spacing={1}
      sx={{
        flexWrap: "wrap",
      }}
    >

      <Button variant="outlined">
        Open Document
      </Button>

      <Button variant="outlined">
        View History
      </Button>

      <Button variant="outlined">
        Request Approval
      </Button>

      <Button variant="outlined">
        Lock Document
      </Button>

    </Stack>
  )
}
