export interface RequirementCoverageSummary {

requirementId:string

artifactCount:number

evidenceCount:number

documentCount:number

assessmentCount:number

}


export function hasRequirementCoverage(
summary:RequirementCoverageSummary
){

return (
summary.artifactCount > 0 ||
summary.evidenceCount > 0 ||
summary.documentCount > 0 ||
summary.assessmentCount > 0
)

}
