export type EvidenceOwnership =
"organization"
|
"provider"


export type EvidenceState =
"collected"
|
"needs-review"
|
"missing"
|
"approved"


export interface AssessmentEvidenceItem {

id:string

name:string

artifactType:string

ownership:EvidenceOwnership

state:EvidenceState

requirement:string

}


export const assessmentEvidencePreview:

AssessmentEvidenceItem[]=[

{
id:"evidence-001",
name:"Access Control Policy",
artifactType:"Document",
ownership:"organization",
state:"approved",
requirement:"AC-1",
},

{
id:"evidence-002",
name:"Configuration Baseline Template",
artifactType:"Provider Template",
ownership:"provider",
state:"approved",
requirement:"CM-2",
},

{
id:"evidence-003",
name:"User Access Review",
artifactType:"Report",
ownership:"organization",
state:"needs-review",
requirement:"AC-2",
},

]


export interface EvidenceReadinessIndicator {

label:string

value:string

}


export const evidenceReadinessPreview:

EvidenceReadinessIndicator[]=[

{
label:"Evidence Coverage",
value:"86%",
},

{
label:"Missing Evidence",
value:"4",
},

{
label:"Review Required",
value:"6",
},

]
