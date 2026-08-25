export interface WorkspaceSwitchTarget {

id:string

name:string

type:
"Organization"
|
"Provider"

}


export interface WorkspaceSwitchRequest {

currentWorkspaceId?:string

targetWorkspaceId:string

targetType:
"Organization"
|
"Provider"

}
