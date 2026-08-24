export interface DocumentEditorState {

  documentId:string

  content:string

  dirty:boolean

  lastSaved?:string

}


export function createDocumentEditorState(
 value:DocumentEditorState,
){

 return value

}


export function markDocumentDirty(
 state:DocumentEditorState,
){

 return {
  ...state,
  dirty:true,
 }

}


export function markDocumentSaved(
 state:DocumentEditorState,
 savedAt:string,
){

 return {
  ...state,
  dirty:false,
  lastSaved:savedAt,
 }

}
