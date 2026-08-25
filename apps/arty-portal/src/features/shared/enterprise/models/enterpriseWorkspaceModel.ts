export interface EnterpriseWorkspaceState {

 id:string

 title:string

 status?:string

 tabs:string[]

}


export function hasWorkspaceTabs(
 workspace:EnterpriseWorkspaceState
){

 return workspace.tabs.length > 0

}
