export interface AssessmentPortfolioColumnDefinition {
  id: string
  label: string
  visible: boolean
  order: number
}

export const defaultAssessmentPortfolioColumns:
  AssessmentPortfolioColumnDefinition[] = [
    { id: "name", label: "Assessment", visible: true, order: 1 },
    { id: "organization", label: "Organization", visible: true, order: 2 },
    { id: "framework", label: "Framework", visible: true, order: 3 },
    { id: "lifecycle", label: "Lifecycle", visible: true, order: 4 },
    { id: "progress", label: "Progress", visible: true, order: 5 },
    { id: "risk", label: "Risk", visible: true, order: 6 },
  ]
