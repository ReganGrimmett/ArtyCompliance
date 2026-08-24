export interface DocumentSearchState {

 query:string

}


export function normalizeDocumentSearch(
 query:string,
){

 return query.trim()

}
