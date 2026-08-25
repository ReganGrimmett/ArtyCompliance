export type RelationshipStatus =

"pending"
|
"active"
|
"suspended"
|
"revoked"


export interface ProviderOrganizationRelationship {

id:string

organization:string

status:RelationshipStatus

accessLevel:string

created:string

}


export const providerRelationshipPreview:

ProviderOrganizationRelationship[]=[

{
id:"relationship-001",
organization:"Acme Defense",
status:"active",
accessLevel:"Managed Assessment Services",
created:"2026-08-01",
},

{
id:"relationship-002",
organization:"Northwind Systems",
status:"pending",
accessLevel:"Assessment Support",
created:"2026-08-20",
},

]


export interface ServiceAgreement {

id:string

organization:string

name:string

status:string

}


export const serviceAgreementWorkspacePreview:

ServiceAgreement[]=[

{
id:"agreement-001",
organization:"Acme Defense",
name:"Managed Compliance Services",
status:"Active",
},

{
id:"agreement-002",
organization:"Northwind Systems",
name:"Assessment Support Agreement",
status:"Pending",
},

]


export interface RelationshipAuditEntry {

id:string

action:string

actor:string

timestamp:string

}


export const relationshipAuditPreview:

RelationshipAuditEntry[]=[

{
id:"audit-001",
action:"Relationship created",
actor:"Provider Administrator",
timestamp:"2026-08-01",
},

{
id:"audit-002",
action:"Access grant updated",
actor:"Provider Administrator",
timestamp:"2026-08-15",
},

]
