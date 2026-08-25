export type WorkspaceActivityAction =
"Created"
|
"Updated"
|
"Submitted"
|
"Approved"
|
"Rejected"
|
"Linked"
|
"Unlinked"


export type WorkspaceActivityEvent = {

id:string

workspaceId:string

objectId:string

objectName:string

action:WorkspaceActivityAction

actorId:string

actorName:string

actorType:
"Provider"
|
"Organization"
|
"System"

timestamp:string

summary:string

}


export const workspaceActivityExamples:WorkspaceActivityEvent[]=[

{
id:"activity-1",
workspaceId:"artifacts",
objectId:"artifact-1",
objectName:"Security Template",
action:"Updated",
actorId:"user-1",
actorName:"Provider Administrator",
actorType:"Provider",
timestamp:"2026-08-25T08:00:00Z",
summary:"Artifact version updated.",
},

]
