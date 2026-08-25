export interface EvidenceFindingRelationship {

evidenceId:string

findingId:string

relationship:
"SupportsFinding"
|
"ResolvesFinding"

}


export function isFindingSupportedByEvidence(
relationship:EvidenceFindingRelationship
){

return Boolean(
relationship.evidenceId &&
relationship.findingId
)

}
