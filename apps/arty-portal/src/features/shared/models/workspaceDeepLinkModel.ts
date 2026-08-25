export interface WorkspaceDeepLink {

workspace:string

objectId:string

}


export function createWorkspaceLink(
workspace:string,
objectId:string
){

return {
workspace,
objectId
}

}
