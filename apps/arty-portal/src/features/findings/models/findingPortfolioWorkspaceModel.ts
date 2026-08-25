export interface FindingPortfolioItem {

id:string

title:string

severity:string

owner:string

status:string

dueDate:string

}


export function isOverdue(
finding:FindingPortfolioItem
){

return Boolean(finding.dueDate)

}
