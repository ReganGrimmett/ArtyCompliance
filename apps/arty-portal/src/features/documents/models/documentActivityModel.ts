export interface DocumentActivityEntry {
  id: string
  action: string
  actor?: string
  timestamp?: string
}


export function createDocumentActivityEntry(
  value: DocumentActivityEntry,
) {
  return value
}
