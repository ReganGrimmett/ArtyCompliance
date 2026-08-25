export interface DocumentLibraryItem {

 id:string

 name:string

 owner:string

 status:
 | "Draft"
 | "Review"
 | "Approved"
 | "Published"
 | "Archived"

 version:string

 lastModified:string

 needsReview:boolean

 expiring:boolean

}


export function requiresDocumentAttention(
 document:DocumentLibraryItem
){

 return (
  document.needsReview ||
  document.expiring
 )

}
