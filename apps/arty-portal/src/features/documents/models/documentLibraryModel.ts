export interface DocumentLibraryFilter {
  search?: string
  status?: string
  owner?: string
}


export interface DocumentSavedView {
  id: string
  name: string
  filters: DocumentLibraryFilter
}


export function applyDocumentSearch(
  documents: Array<{name:string}>,
  search?: string,
) {
  if (!search) {
    return documents
  }

  return documents.filter(
    document =>
      document.name
        .toLowerCase()
        .includes(search.toLowerCase()),
  )
}
