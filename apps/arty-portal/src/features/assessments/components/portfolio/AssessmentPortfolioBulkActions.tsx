import {
  Stack,
  Button,
} from "@mui/material"

export default function AssessmentPortfolioBulkActions() {

  return (
    <Stack
      direction="row"
      spacing={1}
    >

      <Button>
        Assign
      </Button>

      <Button>
        Export
      </Button>

      <Button>
        Favorite
      </Button>

    </Stack>
  )
}
