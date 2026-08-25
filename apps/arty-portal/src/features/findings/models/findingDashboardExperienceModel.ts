export interface FindingDashboardItem {

id:string

title:string

severity:string

riskScore:number

owner:string

status:string

dueDate:string

}


export function isCritical(
finding:FindingDashboardItem
){

return finding.severity === "Critical"

}
