export interface ArtifactWorkspaceState {
search:string
status?:string
ownership?:string
framework?:string
technology?:string
}

export function hasArtifactFilters(
state:ArtifactWorkspaceState
){
return Boolean(
state.search ||
state.status ||
state.ownership ||
state.framework ||
state.technology
)
}
