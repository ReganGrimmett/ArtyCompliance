export type SSPAutosaveState =
| "Editing"
| "Saving"
| "Saved"
| "Failed"


export interface SSPAutosaveSession {

sectionId:string

state:SSPAutosaveState

lastSaved?:string

dirty:boolean

}


export function needsAutosave(
session:SSPAutosaveSession
){

return session.dirty

}
