export type WorkspaceViewMode =
"table" |
"card"


export type WorkspaceSavedView = {

id:string

name:string

filters:Record<string,string>

columns:string[]

}


export type WorkspacePreferences = {

viewMode:WorkspaceViewMode

visibleColumns:string[]

savedViews:WorkspaceSavedView[]

}


export const defaultWorkspacePreferences:
WorkspacePreferences =
{
viewMode:"table",

visibleColumns:[
"name",
"status",
],

savedViews:[],
}
