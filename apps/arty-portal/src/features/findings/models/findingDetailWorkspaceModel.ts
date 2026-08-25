export interface FindingDetailWorkspace {

description:string

requirement:string

objective:string

evidence:string[]

}


export function hasEvidence(
finding:FindingDetailWorkspace
){

return finding.evidence.length > 0

}
