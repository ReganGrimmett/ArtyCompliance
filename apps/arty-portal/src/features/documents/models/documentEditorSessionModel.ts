export type DocumentEditorStatus =
 | "Editing"
 | "Saving"
 | "Saved"
 | "Conflict"
 | "Locked"


export interface DocumentEditorSession {

documentId:string

content:string

status:DocumentEditorStatus

dirty:boolean

lastSaved?:string

}


export function requiresSave(
session:DocumentEditorSession
){

return session.dirty

}
