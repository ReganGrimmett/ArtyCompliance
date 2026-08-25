export interface SSPChangeHistoryItem {

action:string

user:string

timestamp:string

reason?:string

}


export function historyExists(
items:SSPChangeHistoryItem[]
){

return items.length > 0

}
