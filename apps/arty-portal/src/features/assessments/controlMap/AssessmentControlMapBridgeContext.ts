import { createContext, useContext } from 'react'
import type { AssessmentControlMapNavigationBridge } from './assessmentControlMapNavigation'

export const AssessmentControlMapBridgeContext =
  createContext<AssessmentControlMapNavigationBridge | null>(null)

/** Optional for existing isolated workspace consumers; never supplies a permissive fallback. */
export function useAssessmentControlMapBridge() {
  return useContext(AssessmentControlMapBridgeContext)
}
