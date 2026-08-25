export interface EvidenceCollection {

fileName:string

source:string

artifactId:string

requirementId:string

assessmentId?:string

}


export function hasAssessmentLink(
collection:EvidenceCollection
){

return Boolean(collection.assessmentId)

}
