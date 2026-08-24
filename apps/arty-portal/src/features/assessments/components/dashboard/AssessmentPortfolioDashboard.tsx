import {
  Stack,
} from "@mui/material"

import AssessmentPortfolioMetrics from "./AssessmentPortfolioMetrics"
import AssessmentRiskIndicators from "./AssessmentRiskIndicators"
import AssessmentCompletionMetrics from "./AssessmentCompletionMetrics"
import AssessmentTimelineMetrics from "./AssessmentTimelineMetrics"
import AssessmentResourceWorkload from "./AssessmentResourceWorkload"

export default function AssessmentPortfolioDashboard() {

  return (
    <Stack spacing={3}>
      <AssessmentPortfolioMetrics />
      <AssessmentRiskIndicators />
      <AssessmentCompletionMetrics />
      <AssessmentTimelineMetrics />
      <AssessmentResourceWorkload />
    </Stack>
  )
}
