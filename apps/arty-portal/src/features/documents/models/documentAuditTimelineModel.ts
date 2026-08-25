export interface DocumentAuditEvent {

action:string

user:string

timestamp:string

}


export function auditEventCount(
events:DocumentAuditEvent[]
){

return events.length

}
