export type DocumentPermission =
"View"
|
"Edit"
|
"Review"
|
"Approve"
|
"Publish"
|
"Archive"


export interface DocumentPermissionContext {

userId:string

permissions:DocumentPermission[]

}


export function canPerformDocumentAction(
context:DocumentPermissionContext,
permission:DocumentPermission
){

return context.permissions.includes(permission)

}
