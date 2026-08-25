export interface ArtifactColumnPreference {

 id:string

 visible:boolean

 order:number

}


export interface ArtifactSavedView {

 id:string

 name:string

 filters:Record<string,string>

 columns:ArtifactColumnPreference[]

}


export function applyArtifactSavedView(
 view:ArtifactSavedView,
){

 return view

}
