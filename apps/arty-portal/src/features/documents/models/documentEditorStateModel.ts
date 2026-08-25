export type DocumentEditorState =
| "Editing"
| "Saving"
| "Saved"
| "Locked"
| "Conflict"


export interface DocumentEditorSession {

documentId:string

state:DocumentEditorState

dirty:boolean

}


export function requiresSave(
session:DocumentEditorSession
){

return session.dirty

}
