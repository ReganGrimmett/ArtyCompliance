export type EvidenceValidationState =
"Pending"
|
"Validated"
|
"Rejected"


export interface ArtifactEvidenceFile {

id:string

artifactId:string

fileName:string

fileType:string

version:string

fingerprint:string

capturedAt:string

validationState:EvidenceValidationState

}


export const artifactEvidenceFilePreview:

ArtifactEvidenceFile[] = [

{
id:"evidence-file-001",
artifactId:"artifact-001",
fileName:"Access_Control_Policy.pdf",
fileType:"PDF",
version:"1.0",
fingerprint:"SHA256-8A91F2",
capturedAt:"2026-09-02",
validationState:"Validated",
},

{
id:"evidence-file-002",
artifactId:"artifact-002",
fileName:"User_Access_Review.xlsx",
fileType:"Spreadsheet",
version:"2.0",
fingerprint:"SHA256-77BC91",
capturedAt:"2026-09-02",
validationState:"Pending",
},

]

