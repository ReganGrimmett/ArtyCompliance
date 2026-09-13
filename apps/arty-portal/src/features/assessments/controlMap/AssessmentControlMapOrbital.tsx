import AssessmentControlMapDiagram from './AssessmentControlMapDiagram'
import type { AssessmentControlMapDiagramProps } from './AssessmentControlMapDiagram'

/** Compatibility entry point for existing Orbital consumers and regression tests. */
export default function AssessmentControlMapOrbital(props: AssessmentControlMapDiagramProps) {
  return <AssessmentControlMapDiagram {...props} presentation={{ ...props.presentation, visualization: 'orbital' }} />
}
