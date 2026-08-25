export interface DocumentLibraryView {

id:string

name:string

filters:string[]

columns:string[]

}


export function hasSavedView(
view:DocumentLibraryView
){

return view.filters.length > 0

}
