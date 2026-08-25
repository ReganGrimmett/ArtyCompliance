export type AssessmentHealthStatus =

"healthy"
|
"attention-required"
|
"blocked"



export interface AssessmentSummaryMetric {

id:string

label:string

value:string

status:AssessmentHealthStatus

}



export const assessmentSummaryMetrics:

AssessmentSummaryMetric[]=[

{
id:"metric-001",
label:"Overall Progress",
value:"72%",
status:"healthy",
},

{
id:"metric-002",
label:"Evidence Readiness",
value:"86%",
status:"attention-required",
},

{
id:"metric-003",
label:"Document Readiness",
value:"94%",
status:"healthy",
},

{
id:"metric-004",
label:"Open Findings",
value:"6",
status:"attention-required",
},

]



export interface AssessmentResource {

id:string

name:string

role:string

scope:string

}



export const assessmentResourcePreview:

AssessmentResource[]=[

{
id:"resource-001",
name:"Lead Assessor",
role:"Primary Assessor",
scope:"Provider",
},

{
id:"resource-002",
name:"Security Officer",
role:"Organization Contact",
scope:"Organization",
},

]



export interface AssessmentActivityEvent {

id:string

event:string

actor:string

timestamp:string

}



export const assessmentActivityPreview:

AssessmentActivityEvent[]=[

{
id:"activity-001",
event:"Evidence package updated",
actor:"Assessment Team",
timestamp:"2026-09-01",
},

{
id:"activity-002",
event:"QA preparation started",
actor:"QA Reviewer",
timestamp:"2026-09-03",
},

{
id:"activity-003",
event:"Assessment milestone completed",
actor:"Lead Assessor",
timestamp:"2026-09-05",
},

]



export interface AssessmentNavigationItem {

id:string

label:string

route:string

}



export const assessmentNavigation:

AssessmentNavigationItem[]=[

{
id:"requirements",
label:"Requirements",
route:"requirements",
},

{
id:"evidence",
label:"Artifacts / Evidence",
route:"evidence",
},

{
id:"documents",
label:"Documents",
route:"documents",
},

{
id:"ssp",
label:"SSP",
route:"ssp",
},

{
id:"qa",
label:"QA",
route:"qa",
},

{
id:"closure",
label:"Closure",
route:"closure",
},

]
