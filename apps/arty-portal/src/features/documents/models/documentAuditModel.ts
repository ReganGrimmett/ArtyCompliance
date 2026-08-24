export interface DocumentAuditEntry {

 id:string

 action:string

 actor:string

 timestamp:string

}


export function createDocumentAuditEntry(
 value:DocumentAuditEntry,
){

 return value

}
