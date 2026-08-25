export interface SSPEditingSession {

sspId:string

editorId:string

startedAt:string

lastSavedAt:string

locked:boolean

}


export function isSSPEdited(
session:SSPEditingSession
){

return session.locked

}
