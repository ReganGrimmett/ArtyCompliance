export type EvidenceCollectionState =
"requested"
|
"assigned"
|
"submitted"
|
"review"
|
"approved"
|
"rejected"


export interface EvidenceRelationship {

id:string

artifact:string

requirement:string

assessment:string

owner:string

}


export const evidenceRelationshipPreview:

EvidenceRelationship[]=[

{
id:"relationship-001",
artifact:"Access Control Policy",
requirement:"AC-1",
assessment:"CMMC Level 2 Assessment",
owner:"Organization",
},

{
id:"relationship-002",
artifact:"User Access Review",
requirement:"AC-2",
assessment:"CMMC Level 2 Assessment",
owner:"Organization",
},

]


export interface EvidenceRequest {

id:string

title:string

assignedTo:string

state:EvidenceCollectionState

}


export const evidenceRequestPreview:

EvidenceRequest[]=[

{
id:"request-001",
title:"Provide quarterly access review",
assignedTo:"Security Officer",
state:"assigned",
},

{
id:"request-002",
title:"Upload system configuration evidence",
assignedTo:"System Administrator",
state:"requested",
},

]


export interface EvidenceReadiness {

metric:string

value:string

}


export const evidenceReadinessPreview:

EvidenceReadiness[]=[

{
metric:"Requirements Covered",
value:"86%",
},

{
metric:"Pending Review",
value:"5",
},

{
metric:"Missing Evidence",
value:"3",
},

]
