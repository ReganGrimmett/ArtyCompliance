export interface ComplianceObjectGraph {

frameworks:string[]

requirements:string[]

objectives:string[]

documents:string[]

artifacts:string[]

evidence:string[]

ssps:string[]

assessments:string[]

findings:string[]

poams:string[]

}


export function hasTraceabilityChain(
graph:ComplianceObjectGraph
){

return (
graph.requirements.length > 0 &&
graph.assessments.length > 0 &&
graph.findings.length > 0
)

}
