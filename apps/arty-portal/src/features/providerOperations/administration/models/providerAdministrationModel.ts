export type ProviderRole =

"administrator"
|
"assessor"
|
"qa-reviewer"
|
"viewer"



export interface ProviderUser {

id:string

name:string

role:ProviderRole

status:string

}



export const providerUserPreview:

ProviderUser[]=[

{
id:"provider-user-001",
name:"Lead Assessor",
role:"assessor",
status:"Active",
},

{
id:"provider-user-002",
name:"QA Reviewer",
role:"qa-reviewer",
status:"Active",
},

{
id:"provider-user-003",
name:"Provider Administrator",
role:"administrator",
status:"Active",
},

]



export interface ProviderAccessGrant {

id:string

organization:string

access:string

status:string

}



export const providerAccessGrantPreview:

ProviderAccessGrant[]=[

{
id:"grant-001",
organization:"Acme Defense",
access:"Assessment Management",
status:"Active",
},

{
id:"grant-002",
organization:"Northwind Systems",
access:"Evidence Review",
status:"Pending",
},

]



export interface ProviderAuditEvent {

id:string

action:string

actor:string

timestamp:string

}



export const providerAuditPreview:

ProviderAuditEvent[]=[

{
id:"audit-001",
action:"User role updated",
actor:"Provider Administrator",
timestamp:"2026-08-25",
},

{
id:"audit-002",
action:"Organization access granted",
actor:"Provider Administrator",
timestamp:"2026-08-26",
},

]
