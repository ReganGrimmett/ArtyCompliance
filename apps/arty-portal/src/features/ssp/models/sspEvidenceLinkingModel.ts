export interface SSPEvidenceLink {

statementId:string

evidenceId:string

validated:boolean

}


export function canUseEvidence(
link:SSPEvidenceLink
){

return link.validated

}
