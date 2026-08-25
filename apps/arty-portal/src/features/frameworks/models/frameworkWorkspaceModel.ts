export interface FrameworkWorkspaceState {

 id:string

 name:string

 version:string

 domains:number

 controls:number

 objectives:number

}


export function hasFrameworkHierarchy(
 framework:FrameworkWorkspaceState,
){

 return (
  framework.domains > 0 &&
  framework.controls > 0 &&
  framework.objectives > 0
 )

}
