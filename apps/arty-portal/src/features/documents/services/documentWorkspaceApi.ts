export interface DocumentSummary {
  id:string
  name:string
  status:string
  version:string
}


export async function getDocumentLibrary():

Promise<DocumentSummary[]> {

  return []

}


export async function getDocumentWorkspace(
  id:string,
) {

  return {
    id,
    name:"",
    status:"",
    version:"",
  }

}
