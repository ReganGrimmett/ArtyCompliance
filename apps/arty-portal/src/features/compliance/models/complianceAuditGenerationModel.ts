export interface ComplianceAuditCommand {

tenantId:string

actorId:string

objectId:string

action:string

}


export interface GeneratedAuditEvent {

tenantId:string

actorId:string

objectId:string

action:string

createdAt:string

}


export function generateComplianceAudit(
command:ComplianceAuditCommand
):GeneratedAuditEvent {


return {

tenantId:command.tenantId,

actorId:command.actorId,

objectId:command.objectId,

action:command.action,

createdAt:new Date().toISOString()

}

}
