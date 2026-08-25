export interface DocumentLock {

documentId:string

owner:string

created:string

expires:string

}


export function lockOwnedBy(
lock:DocumentLock,
user:string
){

return lock.owner === user

}
