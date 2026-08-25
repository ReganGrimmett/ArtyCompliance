export interface TraceabilityQuery {

objectId:string

objectType:string

}


export interface TraceabilityResult {

requirements:number

artifacts:number

evidence:number

documents:number

findings:number

}


export function hasTraceability(
result:TraceabilityResult
){

return (
result.requirements > 0 ||
result.artifacts > 0 ||
result.evidence > 0 ||
result.documents > 0 ||
result.findings > 0
)

}
