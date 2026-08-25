export interface WorkspaceTimelineEvent {

action:string

user:string

timestamp:string

}


export function hasTimeline(
events:WorkspaceTimelineEvent[]
){

return events.length > 0

}
