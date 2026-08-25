export interface EnterpriseGridColumn {

id:string

label:string

visible:boolean

}


export interface EnterpriseGridState {

search:string

filters:Record<string,string>

columns:EnterpriseGridColumn[]

}


export function hasSearch(
state:EnterpriseGridState
){

return state.search.length > 0

}
