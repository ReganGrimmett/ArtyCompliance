export type SSPRelationshipType =
"Framework"
|
"Requirement"
|
"Objective"
|
"Evidence"
|
"Document"


export interface SSPRelationship {

sspId:string

targetId:string

targetType:SSPRelationshipType

sectionId?:string

}


export function hasSSPTraceability(
relationship:SSPRelationship
){

return Boolean(
relationship.sspId &&
relationship.targetId
)

}
