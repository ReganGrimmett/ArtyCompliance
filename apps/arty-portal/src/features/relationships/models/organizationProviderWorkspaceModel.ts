export type RelationshipWorkspaceType =
"Organizations"
|
"Providers"


export interface RelationshipWorkspaceRecord {

id:string

name:string

status:string

relationship:string

lastActivity:string

}


export const providerOrganizations:RelationshipWorkspaceRecord[]=[

{
id:"org-001",
name:"Acme Defense",
status:"Active",
relationship:"Managed Customer",
lastActivity:"Today",
},

{
id:"org-002",
name:"Beta Aerospace",
status:"Pending",
relationship:"Pending Connection",
lastActivity:"Yesterday",
},

]


export const organizationProviders:RelationshipWorkspaceRecord[]=[

{
id:"provider-001",
name:"Summit 7 Systems",
status:"Active",
relationship:"Compliance Provider",
lastActivity:"Today",
},

]
