export interface WorkspaceAuditResult {

workspace:string

implemented:boolean

validated:boolean

}


export function allWorkspacesValidated(
results:WorkspaceAuditResult[]
){

return results.every(
workspace =>
workspace.implemented &&
workspace.validated
)

}
