export type DocumentEditorState =
| "Draft"
| "Editing"
| "Saving"
| "Saved"
| "Locked"
| "Conflict"


export interface DocumentEditorSession {

state:DocumentEditorState

dirty:boolean

}


export function requiresSave(
session:DocumentEditorSession
){

return session.dirty &&
session.state !== "Locked"

}
