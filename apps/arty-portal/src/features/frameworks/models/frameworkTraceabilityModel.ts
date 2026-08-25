export interface FrameworkTraceability {

requirement:string

objective:string

control:string

artifactIds:string[]

evidenceIds:string[]

assessmentIds:string[]

}


export function hasTraceability(
value:FrameworkTraceability
){

return (
value.artifactIds.length > 0 ||
value.evidenceIds.length > 0 ||
value.assessmentIds.length > 0
)

}
