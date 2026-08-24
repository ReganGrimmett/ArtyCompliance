export type DocumentSortField =
 | "name"
 | "status"
 | "modified"
 | "owner"


export interface DocumentSortState {

 field:DocumentSortField

 direction:
  "asc"
  |
  "desc"

}


export function createDocumentSort(
 value:DocumentSortState,
){

 return value

}
