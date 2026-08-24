export interface AssessmentPortfolioFilter {
  search?: string
  lifecycle?: string
  status?: string
  organizationId?: string
}

export interface AssessmentPortfolioView {
  id: string
  name: string
  filters: AssessmentPortfolioFilter
}

export interface AssessmentPortfolioRow {
  id: string
  name: string
  organizationName: string
  framework: string
  lifecycleStatus: string
  progress: number
  score?: number
  assignedResources: number
}


export function filterAssessmentPortfolio(
  assessments: AssessmentPortfolioRow[],
  filter: AssessmentPortfolioFilter,
) {
  return assessments.filter(
    assessment =>
      (!filter.search ||
        assessment.name
          .toLowerCase()
          .includes(filter.search.toLowerCase()) ||
        assessment.organizationName
          .toLowerCase()
          .includes(filter.search.toLowerCase())) &&
      (!filter.lifecycle ||
        assessment.lifecycleStatus === filter.lifecycle),
  )
}


export function sortAssessmentPortfolio(
  assessments: AssessmentPortfolioRow[],
  field: keyof AssessmentPortfolioRow,
) {
  return [...assessments].sort(
    (a,b) =>
      String(a[field])
        .localeCompare(String(b[field])),
  )
}
