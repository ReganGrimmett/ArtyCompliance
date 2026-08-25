export interface ProviderDashboardMetric {

id:string

label:string

value:string

}


export const providerDashboardMetrics:

ProviderDashboardMetric[]=[

{
id:"metric-001",
label:"Managed Organizations",
value:"24",
},

{
id:"metric-002",
label:"Active Assessments",
value:"18",
},

{
id:"metric-003",
label:"Pending Reviews",
value:"7",
},

]


export interface ProviderResourceAssignment {

id:string

resource:string

assessment:string

role:string

}


export const providerResourceAssignments:

ProviderResourceAssignment[]=[

{
id:"assignment-001",
resource:"Lead Assessor",
assessment:"CMMC Level 2 Assessment",
role:"Primary Assessor",
},

{
id:"assignment-002",
resource:"QA Reviewer",
assessment:"Security Assessment",
role:"Quality Review",
},

]


export interface ServiceAgreementWorkflow {

id:string

organization:string

agreement:string

status:string

}


export const serviceAgreementWorkflows:

ServiceAgreementWorkflow[]=[

{
id:"agreement-workflow-001",
organization:"Acme Defense",
agreement:"Managed Compliance Services",
status:"Active",
},

{
id:"agreement-workflow-002",
organization:"Northwind Systems",
agreement:"Assessment Support",
status:"Pending Approval",
},

]
