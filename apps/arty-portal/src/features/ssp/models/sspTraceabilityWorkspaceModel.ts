export interface SSPTraceability {

statementId:string

requirements:string[]

objectives:string[]

evidence:string[]

assessments:string[]

findings:string[]

}


export function hasTraceability(
value:SSPTraceability
){

return (
value.requirements.length > 0 &&
value.objectives.length > 0
)

}
