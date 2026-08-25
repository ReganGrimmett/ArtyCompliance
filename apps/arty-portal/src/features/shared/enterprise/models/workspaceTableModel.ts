export type WorkspaceTableColumn = {

field:string

label:string

}


export const defaultWorkspaceColumns:
WorkspaceTableColumn[] =
[
{
field:"name",
label:"Name",
},
{
field:"status",
label:"Status",
},
]


export type WorkspaceSelectionHandler =
(
id:string
)=>void
