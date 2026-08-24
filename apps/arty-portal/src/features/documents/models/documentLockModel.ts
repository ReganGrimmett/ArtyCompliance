export interface DocumentLockState {

 documentId:string

 locked:boolean

 lockedBy?:string

 lockedAt?:string

}


export function canEditLockedDocument(
 lock:DocumentLockState,
 userId:string,
){

 if(!lock.locked){
  return true
 }

 return lock.lockedBy === userId

}
