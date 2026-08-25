export interface DocumentRelationship {

 documentId:string

 relatedType:
  | "Framework"
  | "Requirement"
  | "Assessment"
  | "Artifact"
  | "Evidence"

 relatedId:string

}


export function hasDocumentRelationships(
 items:DocumentRelationship[],
){

 return items.length > 0

}
