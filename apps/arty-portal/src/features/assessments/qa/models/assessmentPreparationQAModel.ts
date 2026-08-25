export type PreparationPackageState =

"draft"
|
"ready"
|
"submitted"
|
"qa-review"
|
"returned"
|
"approved"



export interface PreparationPackageItem {

id:string

name:string

category:string

status:string

}


export const preparationPackagePreview:

PreparationPackageItem[]=[

{
id:"package-item-001",
name:"System Security Plan",
category:"Document",
status:"Complete",
},

{
id:"package-item-002",
name:"Evidence Index",
category:"Evidence",
status:"Complete",
},

{
id:"package-item-003",
name:"Assessment Scope",
category:"Configuration",
status:"Complete",
},

]



export interface QAReviewItem {

id:string

issue:string

severity:string

status:string

}



export const qaReviewPreview:

QAReviewItem[]=[

{
id:"qa-001",
issue:"Evidence reference requires clarification",
severity:"Medium",
status:"Open",
},

{
id:"qa-002",
issue:"Document version confirmation required",
severity:"Low",
status:"Resolved",
},

]



export interface PreparationPackageTransition {

from:PreparationPackageState

to:PreparationPackageState

permission:string

}



export const preparationPackageTransitions:

PreparationPackageTransition[]=[

{
from:"draft",
to:"ready",
permission:"Assessment.Prepare",
},

{
from:"ready",
to:"submitted",
permission:"Assessment.SubmitQA",
},

{
from:"submitted",
to:"qa-review",
permission:"Assessment.QAReview",
},

{
from:"qa-review",
to:"returned",
permission:"Assessment.ReturnPreparation",
},

{
from:"qa-review",
to:"approved",
permission:"Assessment.ApprovePreparation",
},

]



export interface SubmissionHistoryEntry {

id:string

action:string

actor:string

timestamp:string

}


export const submissionHistoryPreview:

SubmissionHistoryEntry[]=[

{
id:"history-001",
action:"Preparation package submitted",
actor:"Assessment Lead",
timestamp:"2026-09-05",
},

{
id:"history-002",
action:"QA review started",
actor:"QA Reviewer",
timestamp:"2026-09-06",
},

]
