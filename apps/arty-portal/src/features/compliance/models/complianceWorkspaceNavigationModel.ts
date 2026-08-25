export type ComplianceWorkspace =
"documents"
|
"artifacts"
|
"evidence"
|
"ssp"
|
"findings"
|
"poam"
|
"frameworks"


export interface WorkspaceNavigationContext {

workspace:ComplianceWorkspace

objectId?:string

filter?:string

view?:string

}


export interface WorkspaceNavigationTarget {

path:string

context:WorkspaceNavigationContext

}


export function createWorkspaceTarget(
context:WorkspaceNavigationContext
):WorkspaceNavigationTarget {

return {

path:`/${context.workspace}`,

context

}

}
