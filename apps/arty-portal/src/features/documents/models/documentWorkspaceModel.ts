export interface DocumentWorkspaceItem {

id?:string

documentId?:string

name:string

owner?:string

version:string

status:string

}


export const documentWorkspacePreview:

DocumentWorkspaceItem[]=[

{
id:"doc-001",
documentId:"doc-001",
name:"System Security Plan",
owner:"Organization",
version:"v3",
status:"Approved",
},

{
id:"doc-002",
documentId:"doc-002",
name:"Assessment Template",
owner:"Provider",
version:"v5",
status:"Managed",
},

]

export interface DocumentWorkspaceState {

id?:string

documentId?:string

name?:string

status?:string

version?:string

owner?:string

search:string

selectedDocumentId:string | null

viewMode:string

documents:DocumentWorkspaceItem[]

}


export function createDocumentWorkspaceState(

document?:DocumentWorkspaceItem

):

DocumentWorkspaceState {

return {

id:document?.id,

documentId:document?.id,

name:document?.name,

status:document?.status,

version:document?.version,

owner:document?.owner,

search:"",

selectedDocumentId:document?.id ?? null,

viewMode:"table",

documents:documentWorkspacePreview,

}

}
