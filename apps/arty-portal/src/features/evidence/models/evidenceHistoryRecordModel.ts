export interface EvidenceHistoryRecord {

action:string

previousState?:string

newState:string

user:string

timestamp:string

}


export function historyLength(
records:EvidenceHistoryRecord[]
){

return records.length

}
