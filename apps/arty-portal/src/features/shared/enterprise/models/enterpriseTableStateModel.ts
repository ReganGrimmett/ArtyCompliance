export interface EnterpriseTableColumn {

 id:string

 label:string

 visible:boolean

}


export interface EnterpriseTableState {

 search:string

 filters:Record<string,string>

 columns:EnterpriseTableColumn[]

 sort?:string

}


export function visibleColumns(
 columns:EnterpriseTableColumn[]
){

 return columns.filter(
  column => column.visible
 )

}
