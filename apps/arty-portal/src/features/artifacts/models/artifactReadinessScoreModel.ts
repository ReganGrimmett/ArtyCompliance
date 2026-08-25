export interface ArtifactReadinessInput {

definitionAvailable:boolean

versionCurrent:boolean

evidenceConnected:boolean

validationComplete:boolean

}


export function calculateArtifactReadiness(
input:ArtifactReadinessInput
){

let score=0

if(input.definitionAvailable){
score+=25
}

if(input.versionCurrent){
score+=25
}

if(input.evidenceConnected){
score+=25
}

if(input.validationComplete){
score+=25
}

return score

}
