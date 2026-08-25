export type RiskLevel =
"Low"
|
"Moderate"
|
"High"
|
"Critical"


export interface FindingRiskAssessment {

findingId:string

likelihood:number

impact:number

level:RiskLevel

}


export function calculateRiskScore(
assessment:FindingRiskAssessment
){

return (
assessment.likelihood *
assessment.impact
)

}
