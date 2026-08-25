export interface FrameworkColumnPreference {

 id:string

 visible:boolean

 order:number

}


export interface FrameworkSavedView {

 id:string

 name:string

 filters:Record<string,string>

 columns:FrameworkColumnPreference[]

}


export function applyFrameworkSavedView(
 view:FrameworkSavedView,
){

 return view

}
