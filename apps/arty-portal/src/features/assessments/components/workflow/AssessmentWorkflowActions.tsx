import {
  Button,
  Stack,
} from "@mui/material"

export default function AssessmentWorkflowActions() {

  return (
    <Stack
      direction="row"
      spacing={2}
      sx={{ flexWrap: "wrap" }}
    >

      <Button>
        Submit Preparation
      </Button>

      <Button>
        Send To QA
      </Button>

      <Button>
        Start Assessment
      </Button>

      <Button>
        Close Assessment
      </Button>

    </Stack>
  )
}
