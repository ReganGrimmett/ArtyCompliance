export interface FrameworkRelationships {

requirements:number

artifacts:number

documents:number

evidence:number

assessments:number

findings:number

}


export function relationshipCount(
value:FrameworkRelationships
){

return (
value.requirements +
value.artifacts +
value.documents +
value.evidence +
value.assessments +
value.findings
)

}
