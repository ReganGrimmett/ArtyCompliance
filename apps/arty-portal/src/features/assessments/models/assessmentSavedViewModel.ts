import type {
  AssessmentPortfolioFilterState,
} from "./assessmentPortfolioFilterModel"

import type {
  AssessmentPortfolioColumnDefinition,
} from "./assessmentPortfolioColumnModel"

export interface AssessmentSavedView {
  id: string
  name: string
  filters: AssessmentPortfolioFilterState
  columns: AssessmentPortfolioColumnDefinition[]
  shared: boolean
}
