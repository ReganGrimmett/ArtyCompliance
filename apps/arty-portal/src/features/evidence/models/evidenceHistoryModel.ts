export type EvidenceHistoryAction =
"Submitted"
|
"Reviewed"
|
"Validated"
|
"Rejected"
|
"Updated"


export interface EvidenceHistoryRecord {

evidenceId:string

action:EvidenceHistoryAction

actorId:string

timestamp:string

details?:string

}


export function hasEvidenceHistory(
history:EvidenceHistoryRecord[]
){

return history.length > 0

}
