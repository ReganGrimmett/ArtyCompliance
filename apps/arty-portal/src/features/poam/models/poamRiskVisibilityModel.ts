export interface POAMRiskSummary {

poamId:string

riskLevel:
"Low"
|
"Moderate"
|
"High"
|
"Critical"

overdue:boolean

}


export function requiresAttention(
summary:POAMRiskSummary
){

return (
summary.overdue ||
summary.riskLevel==="Critical" ||
summary.riskLevel==="High"
)

}
