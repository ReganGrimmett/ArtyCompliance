export interface ComplianceTimelineEvent {

objectType:string

objectId:string

action:string

user:string

timestamp:string

previousState?:string

newState?:string

}


export function timelineHasEvents(
events:ComplianceTimelineEvent[]
){

return events.length > 0

}
