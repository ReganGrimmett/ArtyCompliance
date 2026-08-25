export interface ArtifactHistoryEvent {

action:string

user:string

timestamp:string

}


export function artifactHistoryLength(
events:ArtifactHistoryEvent[]
){

return events.length

}
