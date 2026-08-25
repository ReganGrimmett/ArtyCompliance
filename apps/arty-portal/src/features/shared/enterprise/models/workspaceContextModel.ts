export type WorkspaceType =
"provider"
|
"organization"
|
"Provider"
|
"Organization"


export interface WorkspaceContext {

workspaceType:WorkspaceType

workspaceId:string

workspaceName?:string

displayName:string

tenantId:string

relationshipId?:string

}


export interface WorkspaceSwitchTarget {

id:string

name:string

type:WorkspaceType

}


export const workspaceSwitchTargets:

WorkspaceSwitchTarget[]=[

{
id:"provider-main",
name:"Provider Workspace",
type:"provider",
},

{
id:"organization-acme",
name:"Acme Defense",
type:"organization",
},

]
