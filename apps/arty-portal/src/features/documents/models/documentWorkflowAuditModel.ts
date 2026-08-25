export interface DocumentWorkflowAudit {

documentId:string

action:string

actorId:string

timestamp:string

}


export function createWorkflowAudit(
documentId:string,
action:string,
actorId:string
){

return {

documentId,

action,

actorId,

timestamp:
new Date().toISOString()

}

}
