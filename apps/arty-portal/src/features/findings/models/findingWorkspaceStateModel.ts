export interface FindingWorkspaceState {

search:string

severity?:string

status?:string

owner?:string

assessment?:string

}


export function hasFindingFilters(
state:FindingWorkspaceState
){

return Boolean(
state.search ||
state.severity ||
state.status ||
state.owner ||
state.assessment
)

}
