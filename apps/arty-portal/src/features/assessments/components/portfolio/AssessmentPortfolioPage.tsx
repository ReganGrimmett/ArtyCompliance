import {
  Stack,
} from "@mui/material"

import AssessmentPortfolioToolbar from "./AssessmentPortfolioToolbar"
import AssessmentPortfolioTable from "./AssessmentPortfolioTable"

export default function AssessmentPortfolioPage() {

  return (
    <Stack spacing={3}>
      <AssessmentPortfolioToolbar />
      <AssessmentPortfolioTable />
    </Stack>
  )
}
