export interface EvidenceWorkspaceState {
search:string
status?:string
owner?:string
artifact?:string
assessment?:string
}

export function hasEvidenceFilters(
state:EvidenceWorkspaceState
){
return Boolean(
state.search ||
state.status ||
state.owner ||
state.artifact ||
state.assessment
)
}
