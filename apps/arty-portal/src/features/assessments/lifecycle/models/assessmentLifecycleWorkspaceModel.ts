export type AssessmentLifecycleState =

"preparation"
|
"qa-submission"
|
"qa-review"
|
"execution"
|
"closure"
|
"closed"



export interface AssessmentLifecycleTransition {

from:AssessmentLifecycleState

to:AssessmentLifecycleState

permission:string

}



export const assessmentLifecycleTransitions:

AssessmentLifecycleTransition[]=[

{
from:"preparation",
to:"qa-submission",
permission:"Assessment.SubmitQA",
},

{
from:"qa-submission",
to:"qa-review",
permission:"Assessment.QAReview",
},

{
from:"qa-review",
to:"execution",
permission:"Assessment.StartExecution",
},

{
from:"execution",
to:"closure",
permission:"Assessment.Close",
},

{
from:"closure",
to:"closed",
permission:"Assessment.Finalize",
},

]



export interface AssessmentReadinessMetric {

label:string

value:string

}



export const assessmentReadinessPreview:

AssessmentReadinessMetric[]=[

{
label:"Requirements Complete",
value:"92%",
},

{
label:"Evidence Ready",
value:"86%",
},

{
label:"Documents Ready",
value:"94%",
},

{
label:"QA Status",
value:"Pending Review",
},

]



export interface AssessmentClosureSnapshot {

id:string

score:string

outcome:string

status:string

}



export const assessmentClosureSnapshotPreview:

AssessmentClosureSnapshot[]=[

{
id:"snapshot-001",
score:"88%",
outcome:"Certified",
status:"Immutable",
},

]



export interface AssessmentLifecycleEvent {

id:string

state:string

actor:string

timestamp:string

}



export const assessmentLifecycleHistoryPreview:

AssessmentLifecycleEvent[]=[

{
id:"event-001",
state:"Preparation Completed",
actor:"Assessment Team",
timestamp:"2026-09-01",
},

{
id:"event-002",
state:"QA Submitted",
actor:"Assessment Lead",
timestamp:"2026-09-05",
},

]
