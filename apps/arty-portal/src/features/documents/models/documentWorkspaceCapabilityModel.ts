export interface DocumentWorkspaceCapabilities {

 canView:boolean

 canEdit:boolean

 canApprove:boolean

 canPublish:boolean

}


export function canAccessDocumentEditor(
 capabilities:DocumentWorkspaceCapabilities,
){

 return capabilities.canEdit

}


export function canApproveDocument(
 capabilities:DocumentWorkspaceCapabilities,
){

 return capabilities.canApprove

}
