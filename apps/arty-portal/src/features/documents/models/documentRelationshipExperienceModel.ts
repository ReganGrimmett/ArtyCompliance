export type DocumentRelationshipType =
 | "Framework"
 | "Requirement"
 | "Assessment"
 | "Artifact"
 | "Evidence"
 | "Finding"


export interface DocumentRelationshipItem {

 type:DocumentRelationshipType

 id:string

 name:string

}


export function relationshipCount(
 relationships:DocumentRelationshipItem[]
){

 return relationships.length

}
