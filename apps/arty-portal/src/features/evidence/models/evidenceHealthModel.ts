export interface EvidenceHealthInput {

required:boolean

submitted:boolean

validated:boolean

expired:boolean

}


export type EvidenceHealthStatus =
"Healthy"
|
"Missing"
|
"Weak"
|
"Expired"
|
"NeedsReview"


export function calculateEvidenceHealth(
input:EvidenceHealthInput
):EvidenceHealthStatus {


if(!input.required){

return "Healthy"

}


if(!input.submitted){

return "Missing"

}


if(input.expired){

return "Expired"

}


if(!input.validated){

return "NeedsReview"

}


return "Healthy"

}
