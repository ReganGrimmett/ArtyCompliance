export interface FrameworkRelationshipSummary {

requirements:number

artifacts:number

evidence:number

assessments:number

findings:number

}


export function hasRelationships(
summary:FrameworkRelationshipSummary
){

return (
summary.requirements > 0 ||
summary.artifacts > 0 ||
summary.evidence > 0 ||
summary.assessments > 0 ||
summary.findings > 0
)

}
