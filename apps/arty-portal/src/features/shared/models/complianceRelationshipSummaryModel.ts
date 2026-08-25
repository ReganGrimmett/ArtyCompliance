export interface ComplianceRelationshipSummary {

frameworkCount:number

requirementCount:number

documentCount:number

artifactCount:number

evidenceCount:number

assessmentCount:number

findingCount:number

poamCount:number

}


export function relationshipTotal(
summary:ComplianceRelationshipSummary
){

return (
summary.frameworkCount +
summary.requirementCount +
summary.documentCount +
summary.artifactCount +
summary.evidenceCount +
summary.assessmentCount +
summary.findingCount +
summary.poamCount
)

}
