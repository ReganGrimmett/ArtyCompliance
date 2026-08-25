export interface ComplianceRelationshipGraph {

frameworks:string[]

requirements:string[]

objectives:string[]

documents:string[]

artifacts:string[]

evidence:string[]

assessments:string[]

findings:string[]

poams:string[]

}


export function hasComplianceChain(
graph:ComplianceRelationshipGraph
){

return (
graph.requirements.length > 0 &&
graph.assessments.length > 0
)

}
