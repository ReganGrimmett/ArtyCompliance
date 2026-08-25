export interface FindingRiskAssessment {

severity:number

likelihood:number

impact:number

}


export function calculateRiskScore(
risk:FindingRiskAssessment
){

return (
risk.likelihood *
risk.impact
)

}
