export interface WorkspaceOverviewCard {

workspace:string

items:number

attentionItems:number

}


export interface ComplianceWorkspaceOverview {

cards:WorkspaceOverviewCard[]

}


export function totalAttentionItems(
overview:ComplianceWorkspaceOverview
){

return overview.cards.reduce(
(total,card)=>
total + card.attentionItems,
0
)

}
