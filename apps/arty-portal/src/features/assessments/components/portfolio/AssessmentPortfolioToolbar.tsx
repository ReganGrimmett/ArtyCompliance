import {
  Stack,
  TextField,
  Button,
} from "@mui/material"

export default function AssessmentPortfolioToolbar() {

  return (
    <Stack
      direction="row"
      spacing={2}
      sx={{ flexWrap: "wrap" }}
    >

      <TextField
        size="small"
        placeholder="Search assessments"
      />

      <Button>
        Filters
      </Button>

      <Button>
        Saved Views
      </Button>

      <Button>
        Columns
      </Button>

    </Stack>
  )
}
