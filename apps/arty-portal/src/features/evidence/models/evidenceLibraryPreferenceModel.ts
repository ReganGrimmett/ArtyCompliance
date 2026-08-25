export interface EvidenceColumnPreference {

 id:string

 visible:boolean

 order:number

}


export interface EvidenceSavedView {

 id:string

 name:string

 filters:Record<string,string>

 columns:EvidenceColumnPreference[]

}


export function applyEvidenceSavedView(
 view:EvidenceSavedView,
){

 return view

}
