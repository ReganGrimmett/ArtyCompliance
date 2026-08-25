export type EvidenceStatus =

"requested"
|
"submitted"
|
"under-review"
|
"accepted"
|
"rejected"
|
"expired"



export interface AssessmentEvidenceItem {

id:string

artifact:string

requirement:string

owner:string

status:EvidenceStatus

health:string

}



export const assessmentEvidencePreview:

AssessmentEvidenceItem[]=[

{
id:"evidence-001",
artifact:"Access Control Review Report",
requirement:"AC.L2-3.1.1",
owner:"Organization",
status:"submitted",
health:"Ready for Review",
},

{
id:"evidence-002",
artifact:"Audit Configuration Export",
requirement:"AU.L2-3.3.1",
owner:"Organization",
status:"under-review",
health:"Review In Progress",
},

{
id:"evidence-003",
artifact:"Security Architecture Documentation",
requirement:"SC.L2-3.13.1",
owner:"Provider",
status:"accepted",
health:"Validated",
},

{
id:"evidence-004",
artifact:"User Access Listing",
requirement:"AC.L2-3.1.1",
owner:"Organization",
status:"requested",
health:"Missing Submission",
},

]



export interface EvidenceRequest {

id:string

requirement:string

requestedFrom:string

priority:string

status:string

}



export const evidenceRequestPreview:

EvidenceRequest[]=[

{
id:"request-001",
requirement:"AC.L2-3.1.1",
requestedFrom:"Organization Security Officer",
priority:"High",
status:"Open",
},

{
id:"request-002",
requirement:"AU.L2-3.3.1",
requestedFrom:"System Owner",
priority:"Medium",
status:"Pending",
},

]



export interface EvidenceHealthSummary {

total:number

ready:number

attention:number

}



export function calculateEvidenceHealth(

items:AssessmentEvidenceItem[]

):EvidenceHealthSummary{

return {

total:items.length,

ready:
items.filter(
item=>
item.status==="accepted"
||
item.status==="submitted"
).length,

attention:
items.filter(
item=>
item.status==="requested"
||
item.status==="rejected"
||
item.status==="expired"
).length,

}

}
