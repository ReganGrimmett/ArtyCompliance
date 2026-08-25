export type FrameworkRelationshipType =
"Assessment"
|
"Requirement"
|
"Artifact"
|
"Document"
|
"SSP"


export interface FrameworkRelationship {

frameworkId:string

targetId:string

relationshipType:FrameworkRelationshipType

}


export function hasFrameworkUsage(
relationship:FrameworkRelationship
){

return Boolean(
relationship.targetId
)

}
