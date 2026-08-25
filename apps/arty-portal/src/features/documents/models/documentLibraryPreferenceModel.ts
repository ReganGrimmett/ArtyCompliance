export interface DocumentColumnPreference {

 id:string

 visible:boolean

 order:number

}


export interface DocumentSavedView {

 id:string

 name:string

 filters:Record<string,string>

 columns:DocumentColumnPreference[]

}


export function applyDocumentSavedView(
 view:DocumentSavedView,
){

 return view

}
