export type SSPEditorState =
| "Viewing"
| "Editing"
| "Saving"
| "Saved"


export interface SSPEditorSession {

state:SSPEditorState

dirty:boolean

}


export function requiresSave(
session:SSPEditorSession
){

return (
session.dirty &&
session.state !== "Saving"
)

}
