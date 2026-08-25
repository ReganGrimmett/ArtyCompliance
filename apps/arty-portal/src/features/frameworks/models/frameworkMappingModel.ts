export type FrameworkMappingType =
"ControlToRequirement"
|
"RequirementToObjective"
|
"RequirementToArtifact"
|
"RequirementToEvidence"


export interface FrameworkMapping {

sourceId:string

targetId:string

mappingType:FrameworkMappingType

}


export function isValidFrameworkMapping(
mapping:FrameworkMapping
){

return Boolean(
mapping.sourceId &&
mapping.targetId
)

}
