export type ReportingScope =

"provider"
|
"organization"



export interface ReportingMetric {

id:string

label:string

value:string

scope:ReportingScope

category:string

}



export const reportingAnalyticsPreview:

ReportingMetric[]=[

{
id:"metric-001",
label:"Assessment Completion",
value:"78%",
scope:"provider",
category:"Assessment",
},

{
id:"metric-002",
label:"Evidence Readiness",
value:"86%",
scope:"organization",
category:"Evidence",
},

{
id:"metric-003",
label:"Open Findings",
value:"14",
scope:"organization",
category:"Findings",
},

{
id:"metric-004",
label:"Managed Organizations",
value:"24",
scope:"provider",
category:"Operations",
},

]



export interface AssessmentAnalytics {

label:string

value:string

}



export const assessmentAnalyticsPreview:

AssessmentAnalytics[]=[

{
label:"Active Assessments",
value:"18",
},

{
label:"Completed Assessments",
value:"42",
},

{
label:"Average Readiness",
value:"81%",
},

]



export interface ReportPermission {

report:string

permission:string

}



export const reportPermissionPreview:

ReportPermission[]=[

{
report:"Organization Compliance Report",
permission:"Organization.Report.View",
},

{
report:"Provider Operations Report",
permission:"Provider.Report.View",
},

{
report:"Assessment Analytics Export",
permission:"Assessment.Report.Export",
},

]
