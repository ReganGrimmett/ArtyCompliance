export type DocumentAuditAction =
"Created"
|
"Edited"
|
"Reviewed"
|
"Approved"
|
"Published"
|
"Archived"


export interface DocumentAuditEvent {

documentId:string

action:DocumentAuditAction

actorId:string

timestamp:string

details?:string

}
