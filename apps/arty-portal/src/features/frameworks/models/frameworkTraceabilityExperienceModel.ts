export interface RequirementTraceability {

requirement:string

control:string

objective:string

artifactIds:string[]

evidenceIds:string[]

assessmentIds:string[]

findingIds:string[]

}


export function hasTraceability(
value:RequirementTraceability
){

return (
value.artifactIds.length > 0 &&
value.assessmentIds.length > 0
)

}
