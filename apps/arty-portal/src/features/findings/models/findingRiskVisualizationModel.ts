export interface FindingRisk {

likelihood:number

impact:number

}


export function calculateRisk(
risk:FindingRisk
){

return risk.likelihood * risk.impact

}
