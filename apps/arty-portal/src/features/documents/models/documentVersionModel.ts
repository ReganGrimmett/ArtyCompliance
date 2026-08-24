export interface DocumentVersionModel {
  version: string
  author?: string
  date?: string
  summary?: string
}


export function createDocumentVersion(
  value: DocumentVersionModel,
) {
  return value
}
