export interface SSPWorkspaceState {

 id:string

 name:string

 completion:number

 version:string

}


export function isSSPComplete(
 state:SSPWorkspaceState,
){

 return state.completion === 100

}
