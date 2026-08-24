export interface AssessmentSearchState {
  query: string
  recentSearches: string[]
}

export function createAssessmentSearchState(
  query = "",
): AssessmentSearchState {
  return {
    query,
    recentSearches: [],
  }
}
