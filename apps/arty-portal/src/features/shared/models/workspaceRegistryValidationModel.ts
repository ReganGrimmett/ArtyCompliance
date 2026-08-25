export interface WorkspaceRegistryEntry {

name:string

available:boolean

}


export function allWorkspacesAvailable(
entries:WorkspaceRegistryEntry[]
){

return entries.every(
entry=>entry.available
)

}
