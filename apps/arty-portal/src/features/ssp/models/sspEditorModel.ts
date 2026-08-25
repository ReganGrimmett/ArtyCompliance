export interface SSPEditorState {

 sectionId:string

 content:string

 dirty:boolean

 autosaveStatus:
  | "Saved"
  | "Saving"
  | "Pending"

}


export function requiresAutosave(
 state:SSPEditorState,
){

 return state.dirty

}
