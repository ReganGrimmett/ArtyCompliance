export interface ArtifactHistoryEvent {

action:string

user:string

timestamp:string

}


export function historyCount(
events:ArtifactHistoryEvent[]
){

return events.length

}
