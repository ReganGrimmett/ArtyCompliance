export interface POAMEvidenceUpdate {

poamId:string

evidenceId:string

updateType:
"Added"
|
"Updated"
|
"Validated"

}


export function supportsRemediation(
update:POAMEvidenceUpdate
){

return Boolean(
update.evidenceId &&
update.poamId
)

}
