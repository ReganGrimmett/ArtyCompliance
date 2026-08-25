export interface SSPWorkspaceState {

search:string

selectedSection?:string

selectedRequirement?:string

}

export function hasSelectedSection(
state:SSPWorkspaceState
){

return Boolean(
state.selectedSection
)

}
