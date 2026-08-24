export interface DocumentPermissionContext {
  canView:boolean
  canEdit:boolean
  canApprove:boolean
}


export function canEditDocument(
  context:DocumentPermissionContext,
){

  return context.canEdit

}
