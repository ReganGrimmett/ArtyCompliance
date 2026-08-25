export interface ManagedOrganization {

id:string

name:string

assessmentCount:string

relationshipStatus:string

}


export const managedOrganizationPreview:

ManagedOrganization[]=[

{
id:"managed-org-001",
name:"Acme Defense",
assessmentCount:"4",
relationshipStatus:"Active",
},

{
id:"managed-org-002",
name:"Northwind Systems",
assessmentCount:"2",
relationshipStatus:"Active",
},

]


export interface ProviderResource {

id:string

name:string

role:string

availability:string

}


export const providerResourcePreview:

ProviderResource[]=[

{
id:"resource-001",
name:"Lead Assessor",
role:"Assessment Resource",
availability:"Available",
},

{
id:"resource-002",
name:"QA Reviewer",
role:"Quality Assurance",
availability:"Assigned",
},

]


export interface ProviderMetric {

label:string

value:string

}


export const providerMetricPreview:

ProviderMetric[]=[

{
label:"Managed Organizations",
value:"24",
},

{
label:"Active Assessments",
value:"18",
},

{
label:"Assessment Completion",
value:"78%",
},

]

export interface ProviderOperation {

id:string

name:string

organization?:{
name:string
}

status:string

owner:string

}


export const providerOperationsPreview:

ProviderOperation[]=[

{
id:"operation-001",
name:"Managed Assessment Delivery",
organization:{
name:"Managed Assessment Delivery",
},
status:"Active",
owner:"Provider Operations",
},

{
id:"operation-002",
name:"Quality Assurance Review",
organization:{
name:"Quality Assurance Review",
},
status:"Active",
owner:"QA Team",
},

{
id:"operation-003",
name:"Organization Relationship Management",
organization:{
name:"Organization Relationship Management",
},
status:"Active",
owner:"Provider Administration",
},

]
