export interface EvidenceHistoryEvent {
action:string
user:string
timestamp:string
}


export function hasHistory(
events:EvidenceHistoryEvent[]
){
return events.length > 0
}
