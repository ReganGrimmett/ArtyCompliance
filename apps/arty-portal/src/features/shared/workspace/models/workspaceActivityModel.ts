export interface WorkspaceActivity {

 id:string

 action:string

 actor:string

 timestamp:string

}


export function createWorkspaceActivity(
 value:WorkspaceActivity,
){

 return value

}
