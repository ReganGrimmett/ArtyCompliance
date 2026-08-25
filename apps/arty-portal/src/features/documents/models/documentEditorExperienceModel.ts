export interface DocumentEditorState {

 documentId:string

 content:string

 locked:boolean

 autosave:
 | "Saved"
 | "Saving"
 | "Pending"

 version:string

}


export function canEditDocument(
 state:DocumentEditorState
){

 return !state.locked

}
