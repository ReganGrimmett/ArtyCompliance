export interface EvidenceReadinessInput {

requiredEvidence:number

validatedEvidence:number

missingEvidence:number

}


export interface EvidenceReadiness {

percentage:number

ready:boolean

}


export function calculateEvidenceReadiness(
input:EvidenceReadinessInput
):EvidenceReadiness {


if(input.requiredEvidence===0){

return {

percentage:100,

ready:true

}

}


const percentage=Math.round(
(
input.validatedEvidence /
input.requiredEvidence
)
*100
)


return {

percentage,

ready:
input.missingEvidence===0

}

}
