export interface WorkspaceContextItem {

label:string

value:string

}


export interface WorkspaceContextPanel {

objectType:string

objectId:string

items:WorkspaceContextItem[]

}


export function hasContextItems(
panel:WorkspaceContextPanel
){

return panel.items.length > 0

}
