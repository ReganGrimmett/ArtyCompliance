export interface FrameworkWorkspaceState {

search:string

status?:string

version?:string

owner?:string

}

export function hasFrameworkFilters(
state:FrameworkWorkspaceState
){

return Boolean(
state.search ||
state.status ||
state.version ||
state.owner
)

}
