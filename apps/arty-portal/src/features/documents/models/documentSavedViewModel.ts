import type {
 DocumentLibraryFilterState,
} from "./documentLibraryFilterModel"


export interface DocumentSavedView {

 id:string

 name:string

 filters:DocumentLibraryFilterState

}


export function createDocumentSavedView(
 value:DocumentSavedView,
){

 return value

}
