export interface EnterpriseColumn {
 id:string
 label:string
 visible:boolean
}


export interface EnterpriseSavedView {

 id:string

 name:string

 filters:Record<string,string>

 columns:EnterpriseColumn[]

}


export function visibleColumns(
 columns:EnterpriseColumn[]
){

 return columns.filter(
  x=>x.visible
 )

}
