export interface DocumentLockState {

 locked:boolean

 owner?:string

 lockedAt?:string

}


export function isDocumentLocked(
 lock:DocumentLockState
){

 return lock.locked

}
