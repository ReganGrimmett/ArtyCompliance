export type ComplianceOperationalState =
"Draft"
|
"Active"
|
"Review"
|
"Approved"
|
"Published"
|
"Closed"


export interface DocumentOperationalState {

documentId:string

state:ComplianceOperationalState

version:number

requiresReview:boolean

}

export interface EvidenceOperationalState {

evidenceId:string

state:
"Requested"
|
"Submitted"
|
"Validated"
|
"Rejected"
|
"Expired"

expirationDate?:string

}

export interface SSPOperationalState {

sspId:string

state:
"Draft"
|
"Review"
|
"Approved"
|
"Published"

version:number

}

export interface FindingOperationalState {

findingId:string

state:
"Open"
|
"Accepted"
|
"Remediating"
|
"Resolved"
|
"Closed"

riskLevel:
"Low"
|
"Moderate"
|
"High"
|
"Critical"

}

export interface FrameworkUsageState {

frameworkId:string

assessmentCount:number

requirementCount:number

active:boolean

}


export function requiresComplianceAttention(
state:
DocumentOperationalState
|
EvidenceOperationalState
|
FindingOperationalState
){

return (
state.state==="Review" ||
state.state==="Rejected" ||
state.state==="Expired" ||
state.state==="Open"
)

}

export function hasComplianceRisk(
value:{
documentsNeedingReview:number,
missingEvidence:number,
openFindings:number
}
){

return (
value.documentsNeedingReview > 0 ||
value.missingEvidence > 0 ||
value.openFindings > 0
)

}
