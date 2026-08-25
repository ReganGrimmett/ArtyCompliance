export type DocumentCommand =
"CreateDocument"
|
"UpdateDocument"
|
"SubmitReview"
|
"ApproveDocument"
|
"PublishDocument"
|
"ArchiveDocument"


export interface DocumentCommandRequest {

tenantId:string

documentId?:string

actorId:string

command:DocumentCommand

reason?:string

}


export function isValidDocumentCommand(
command:DocumentCommand
){

return Boolean(command)

}
