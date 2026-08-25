export type RelationshipPartyType =
"Provider"
|
"Organization"


export type RelationshipStatus =
"Pending"
|
"Active"
|
"Suspended"
|
"Closed"


export interface RelationshipWorkspaceItem {

id:string

name:string

partyType:RelationshipPartyType

status:RelationshipStatus

description:string

}


export const relationshipWorkspacePreview:
RelationshipWorkspaceItem[] = [

{
id:"org-001",
name:"Acme Defense",
partyType:"Organization",
status:"Active",
description:
"Managed compliance relationship",
},

{
id:"org-002",
name:"Beta Aerospace",
partyType:"Organization",
status:"Pending",
description:
"Awaiting relationship approval",
},

]
