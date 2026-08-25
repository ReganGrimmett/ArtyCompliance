export interface DocumentWorkspaceQuery {

tenantId:string

search?:string

status?:string

ownerId?:string

frameworkId?:string

assessmentId?:string

}


export interface DocumentWorkspaceResult {

documentId:string

name:string

status:string

ownerId:string

version:number

lastModified:string

}


export function matchesDocumentQuery(
document:DocumentWorkspaceResult,
query:DocumentWorkspaceQuery
){

return (
!query.status ||
document.status===query.status
)

}
