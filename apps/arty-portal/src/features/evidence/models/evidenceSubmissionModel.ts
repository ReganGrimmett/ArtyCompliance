export interface EvidenceSubmission {

submissionId:string

evidenceId:string

submittedBy:string

submittedAt:string

fileReference:string

}


export function hasEvidenceSubmission(
submission:EvidenceSubmission
){

return Boolean(
submission.fileReference
)

}
