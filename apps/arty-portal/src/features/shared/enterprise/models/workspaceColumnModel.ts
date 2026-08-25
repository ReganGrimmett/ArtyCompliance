export type WorkspaceColumnDefinition = {

field:string

label:string

visible:boolean

sortable:boolean

}


export function visibleWorkspaceColumns(
columns:WorkspaceColumnDefinition[]
){

return columns.filter(
column =>
column.visible,
)

}
