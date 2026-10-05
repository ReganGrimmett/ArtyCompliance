import { apiClient } from './client'
import type { ArtifactApplicabilityDefinition } from './artifactApplicabilityConfiguration'
export type AssessmentArtifactScope = {
 targetOrganizationId: string; assessmentId: string; concurrencyToken: string
 definitions: ArtifactApplicabilityDefinition[]
 selections: { definitionId: string; valueId: string; definitionName: string; valueName: string; available: boolean }[]
}
const base = (target: string, assessment: string) => `/api/organizations/${target}/assessments/${assessment}/applicability/artifact-scope`
export async function getAssessmentArtifactScope(target: string, assessment: string, signal?: AbortSignal) {
 return (await apiClient.get<AssessmentArtifactScope>(base(target,assessment),{signal})).data
}
export async function saveAssessmentArtifactScope(target: string, assessment: string, expectedConcurrencyToken: string,
 selections: { definitionId: string; valueIds: string[] }[], signal?: AbortSignal) {
 return (await apiClient.put<{assessmentId:string;concurrencyToken:string}>(base(target,assessment),{expectedConcurrencyToken,selections},{signal})).data
}