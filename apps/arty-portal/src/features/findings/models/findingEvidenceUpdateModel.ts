export type EvidenceUpdateState =
 | "Requested"
 | "Submitted"
 | "Validated"


export interface FindingEvidenceUpdate {

 findingId:string

 state:EvidenceUpdateState

}


export function isValidated(
 update:FindingEvidenceUpdate
){

 return update.state === "Validated"

}
