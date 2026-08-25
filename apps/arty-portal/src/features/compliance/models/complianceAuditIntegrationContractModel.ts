export interface ComplianceAuditEvent {

tenantId:string

actorId:string

objectId:string

action:string

timestamp:string

}


export function isAuditEventValid(
event:ComplianceAuditEvent
){

return Boolean(
event.tenantId &&
event.actorId &&
event.objectId &&
event.action
)

}
