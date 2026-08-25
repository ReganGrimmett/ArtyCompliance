export interface ComplianceLifecycleStage {

name:string

objectType:string

count:number

status:
"Complete"
|
"InProgress"
|
"Attention"

}


export interface ComplianceLifecycleExperience {

stages:ComplianceLifecycleStage[]

}


export function getLifecycleCompletion(
experience:ComplianceLifecycleExperience
){

const total =
experience.stages.length

const completed =
experience.stages.filter(
stage =>
stage.status==="Complete"
)
.length


return total === 0
? 0
: Math.round(
(completed / total) * 100
)

}
