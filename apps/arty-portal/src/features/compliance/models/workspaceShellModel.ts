export interface ComplianceWorkspaceHeader {

title:string

description:string

status?:string

owner?:string

}


export interface WorkspaceBreadcrumb {

label:string

path:string

}


export interface WorkspaceAction {

id:string

label:string

type:
"Primary"
|
"Secondary"
|
"Danger"

}


export interface WorkspaceShellConfiguration {

header:ComplianceWorkspaceHeader

breadcrumbs:WorkspaceBreadcrumb[]

actions:WorkspaceAction[]

}
