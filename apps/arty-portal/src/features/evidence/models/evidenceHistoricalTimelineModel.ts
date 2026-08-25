export interface EvidenceTimelineEvent {

action:string

user:string

timestamp:string

previousState?:string

newState:string

}


export function timelineCount(
events:EvidenceTimelineEvent[]
){

return events.length

}
