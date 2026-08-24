export interface DocumentVersionHistoryEntry {

 version:string

 createdBy:string

 createdAt:string

 summary:string

}


export function createDocumentVersionHistoryEntry(
 value:DocumentVersionHistoryEntry,
){

 return value

}
