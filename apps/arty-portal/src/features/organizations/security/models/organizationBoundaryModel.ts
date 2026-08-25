export interface OrganizationBoundaryIndicator {

organizationId:string

organizationName:string

tenantIsolationStatus:string

dataScope:string

}


export const organizationBoundaryPreview:

OrganizationBoundaryIndicator={

organizationId:"org-001",

organizationName:"Acme Defense",

tenantIsolationStatus:"Protected",

dataScope:"Organization Tenant Only",

}


export interface OrganizationAccessGrant {

id:string

provider:string

permission:string

status:string

}


export const organizationAccessGrantPreview:

OrganizationAccessGrant[]=[

{
id:"grant-001",
provider:"Arty Compliance Provider",
permission:"Assessment Management",
status:"Active",
},

{
id:"grant-002",
provider:"External Assessment Partner",
permission:"Evidence Review",
status:"Pending",
},

]
