export interface FindingRisk {

likelihood:number

impact:number

severity:string

}


export function calculateRiskScore(
risk:FindingRisk
){

return risk.likelihood * risk.impact

}
