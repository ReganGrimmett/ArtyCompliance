export type OrganizationRelationshipStatus =
"active"
|
"pending"
|
"suspended"


export interface OrganizationWorkspaceItem {

id:string

name:string

industry:string

status:string

relationshipStatus:OrganizationRelationshipStatus

assessments:string

}


export const organizationWorkspacePreview:

OrganizationWorkspaceItem[]=[

{
id:"org-001",
name:"Acme Defense",
industry:"Defense Contractor",
status:"Active",
relationshipStatus:"active",
assessments:"4",
},

{
id:"org-002",
name:"Northwind Systems",
industry:"Technology",
status:"Active",
relationshipStatus:"active",
assessments:"2",
},

]


export interface OrganizationContact {

id:string

name:string

role:string

}


export const organizationContactsPreview:

OrganizationContact[]=[

{
id:"contact-001",
name:"Security Officer",
role:"Primary Contact",
},

{
id:"contact-002",
name:"Compliance Manager",
role:"Assessment Contact",
},

]


export interface ServiceAgreementSummary {

id:string

name:string

status:string

}


export const serviceAgreementPreview:

ServiceAgreementSummary[]=[

{
id:"agreement-001",
name:"Managed Assessment Services",
status:"Active",
},

]

export interface OrganizationRelationship {

id:string

name:string

organization:{
name:string
}

provider:string

status:string

access:string

}


export const organizationRelationshipPreview:

OrganizationRelationship[]=[

{
id:"relationship-001",
name:"Acme Defense",
organization:{
name:"Acme Defense",
},
provider:"Arty Compliance Provider",
status:"Active",
access:"Managed Assessment Services",
},

{
id:"relationship-002",
name:"Northwind Systems",
organization:{
name:"Northwind Systems",
},
provider:"Arty Compliance Provider",
status:"Pending",
access:"Assessment Support",
},

]
