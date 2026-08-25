export interface DocumentLockRecord {

documentId:string

lockedBy:string

lockedAt:string

expiresAt:string

}


export function isLockActive(
lock:DocumentLockRecord,
currentTime:string
){

return currentTime < lock.expiresAt

}
