export interface DocumentRelationshipSummary {

frameworks:number

assessments:number

artifacts:number

evidence:number

findings:number

}


export function hasComplianceUsage(
value:DocumentRelationshipSummary
){

return (
value.frameworks > 0 ||
value.assessments > 0 ||
value.artifacts > 0 ||
value.evidence > 0 ||
value.findings > 0
)

}
