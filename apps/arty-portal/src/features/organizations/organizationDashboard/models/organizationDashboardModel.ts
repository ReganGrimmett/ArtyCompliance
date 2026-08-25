export interface OrganizationDashboardMetric {

id:string

label:string

value:string

}


export const organizationDashboardMetrics:

OrganizationDashboardMetric[]=[

{
id:"metric-001",
label:"Assessment Readiness",
value:"82%",
},

{
id:"metric-002",
label:"Evidence Coverage",
value:"86%",
},

{
id:"metric-003",
label:"Open Findings",
value:"8",
},

]



export interface OrganizationUser {

id:string

name:string

role:string

status:string

}



export const organizationUsersPreview:

OrganizationUser[]=[

{
id:"user-001",
name:"Security Officer",
role:"Administrator",
status:"Active",
},

{
id:"user-002",
name:"System Owner",
role:"Contributor",
status:"Active",
},

]



export interface OrganizationSetting {

label:string

value:string

}



export const organizationSettingsPreview:

OrganizationSetting[]=[

{
label:"Tenant Storage",
value:"Organization Managed",
},

{
label:"Assessment Notifications",
value:"Enabled",
},

{
label:"External Access",
value:"Controlled",
},

]
