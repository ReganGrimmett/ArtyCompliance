export interface AssessmentPortfolioFilterState {
  search?: string
  lifecycle?: string
  organizationId?: string
  framework?: string
  providerId?: string
  assessorId?: string
  risk?: string
  completion?: string
  startDate?: string
  endDate?: string
}

export const emptyAssessmentPortfolioFilter: AssessmentPortfolioFilterState = {}
