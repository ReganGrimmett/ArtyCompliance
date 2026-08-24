import {
  Stack,
  TextField,
} from "@mui/material"

export default function AssessmentPortfolioFilters() {

  return (
    <Stack spacing={2}>

      <TextField
        label="Lifecycle"
        size="small"
      />

      <TextField
        label="Organization"
        size="small"
      />

      <TextField
        label="Risk"
        size="small"
      />

    </Stack>
  )
}
