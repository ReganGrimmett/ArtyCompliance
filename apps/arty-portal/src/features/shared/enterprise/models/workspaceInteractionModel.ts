export type WorkspaceSortDirection =
"asc" |
"desc"


export type WorkspaceInteractionState = {

search:string

filters:Record<string,string>

sort?:{
field:string
direction:WorkspaceSortDirection
}

selectedObjectId?:string

viewMode:
"table" |
"card"

}


export const defaultWorkspaceInteractionState:
WorkspaceInteractionState =
{
search:"",
filters:{},
viewMode:"table",
}
