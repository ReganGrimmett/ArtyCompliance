import {
  Button,
  Stack,
} from "@mui/material"

import {
  useAssessmentWorkspace,
} from "./AssessmentWorkspaceContext"


export default function AssessmentWorkspaceActionToolbar() {

  const {
    workspace,
  } = useAssessmentWorkspace()


  return (
    <Stack
      direction="row"
      spacing={1}
      sx={{ flexWrap: "wrap" }}
    >

      <Button
        variant="contained"
      >
        Continue Assessment
      </Button>

      <Button
        variant="outlined"
      >
        Review Status
      </Button>

      <Button
        variant="outlined"
      >
        View Evidence
      </Button>

      <Button
        variant="outlined"
      >
        {workspace.lifecycleStatus === "Closure"
          ? "Close Assessment"
          : "Assessment Actions"}
      </Button>

    </Stack>
  )

}
