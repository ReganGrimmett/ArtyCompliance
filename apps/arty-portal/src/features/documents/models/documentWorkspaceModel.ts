export interface DocumentWorkspaceState {
  documentId: string
  name: string
  status: string
  version: string
  owner?: string
  lastModified?: string
}


export interface DocumentRelationship {
  id: string
  type: string
  name: string
}


export function createDocumentWorkspaceState(
  input: DocumentWorkspaceState,
): DocumentWorkspaceState {
  return {
    ...input,
  }
}
