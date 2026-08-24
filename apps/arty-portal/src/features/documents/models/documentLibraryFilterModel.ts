export interface DocumentLibraryFilterState {

 search?:string

 status?:string

 owner?:string

 framework?:string

 assessment?:string

 reviewState?:string

}


export function createDocumentLibraryFilter(
 value:DocumentLibraryFilterState,
){

 return value

}


export function matchesDocumentFilter(
 document:{
  name:string
  status:string
 },
 filter:DocumentLibraryFilterState,
){

 if(
  filter.search &&
  !document.name
   .toLowerCase()
   .includes(
    filter.search.toLowerCase(),
   )
 ){
  return false
 }


 if(
  filter.status &&
  document.status !== filter.status
 ){
  return false
 }


 return true

}
