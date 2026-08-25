export interface FindingHistoryEvent {

 action:string

 user:string

 timestamp:string

}


export function historyEntries(
 events:FindingHistoryEvent[]
){

 return events.length

}
