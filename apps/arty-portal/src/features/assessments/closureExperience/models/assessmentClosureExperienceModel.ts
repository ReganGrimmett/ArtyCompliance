export type ClosureState =

"ready"
|
"pending-confirmation"
|
"closed"



export interface ClosureMetric {

label:string

value:string

}



export const closureMetrics:

ClosureMetric[]=[

{
label:"Final Score",
value:"94%",
},

{
label:"Requirements Met",
value:"108 / 110",
},

{
label:"Evidence Accepted",
value:"96%",
},

{
label:"Open Findings",
value:"0",
},

]



export interface FinalDetermination {

id:string

outcome:string

score:string

date:string

}



export const finalDeterminationPreview:

FinalDetermination[]=[

{
id:"determination-001",
outcome:"Certified",
score:"94%",
date:"2026-10-15",
},

]



export interface ImmutableClosureSnapshot {

id:string

version:string

created:string

assessmentState:string

immutable:boolean

}



export const immutableSnapshotPreview:

ImmutableClosureSnapshot[]=[

{
id:"snapshot-001",
version:"1.0",
created:"2026-10-15",
assessmentState:"Closed",
immutable:true,
},

]



export interface ClosureVisibility {

audience:string

visibleInformation:string[]

}



export const closureVisibilityPreview:

ClosureVisibility[]=[

{
audience:"Organization",
visibleInformation:[
"Final Score",
"Outcome",
"Closure Date",
],
},

{
audience:"Provider",
visibleInformation:[
"Final Score",
"Outcome",
"Assessor Notes",
"C3PAO Notes",
"Closure History",
],
},

]



export interface ClosureHistory {

id:string

event:string

actor:string

timestamp:string

}



export const closureHistoryPreview:

ClosureHistory[]=[

{
id:"closure-history-001",
event:"Final determination approved",
actor:"Lead Assessor",
timestamp:"2026-10-15",
},

{
id:"closure-history-002",
event:"Immutable snapshot generated",
actor:"System",
timestamp:"2026-10-15",
},

]
