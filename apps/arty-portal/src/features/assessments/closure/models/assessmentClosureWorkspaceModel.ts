export type AssessmentOutcome =

"certified"
|
"conditional"
|
"not-certified"



export interface ClosureFormData {

finalScore:string

outcome:AssessmentOutcome

assessmentNotes:string

providerNotes:string

organizationNotes:string

}



export const closureFormPreview:

ClosureFormData={

finalScore:"92%",

outcome:"certified",

assessmentNotes:"Assessment completed successfully.",

providerNotes:"Internal assessor observations retained.",

organizationNotes:"Final assessment result available.",

}



export interface ClosureSnapshot {

id:string

assessmentId:string

version:string

score:string

outcome:string

closedDate:string

immutable:boolean

}



export const closureSnapshotPreview:

ClosureSnapshot[]=[

{
id:"snapshot-001",
assessmentId:"assessment-001",
version:"1.0",
score:"92%",
outcome:"Certified",
closedDate:"2026-10-15",
immutable:true,
},

]



export interface ClosureHistoryEvent {

id:string

event:string

actor:string

timestamp:string

}



export const closureHistoryPreview:

ClosureHistoryEvent[]=[

{
id:"closure-event-001",
event:"Final determination recorded",
actor:"Lead Assessor",
timestamp:"2026-10-15",
},

{
id:"closure-event-002",
event:"Snapshot created",
actor:"System",
timestamp:"2026-10-15",
},

]
