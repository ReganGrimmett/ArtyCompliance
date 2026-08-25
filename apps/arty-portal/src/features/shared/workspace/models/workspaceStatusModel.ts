export interface WorkspaceStatus {

 label:string

 value:string

 severity:
  | "success"
  | "warning"
  | "error"
  | "neutral"

}


export function createWorkspaceStatus(
 value:WorkspaceStatus,
){

 return value

}
