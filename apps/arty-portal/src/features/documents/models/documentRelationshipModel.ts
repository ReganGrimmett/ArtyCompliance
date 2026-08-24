export interface DocumentRelationshipModel {
  objectType: string
  objectId: string
  objectName: string
}


export function createDocumentRelationship(
  value: DocumentRelationshipModel,
) {
  return value
}
