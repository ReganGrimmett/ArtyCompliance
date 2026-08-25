export interface RiskAcceptance {

 poamId:string

 approved:boolean

 approver?:string

 expirationDate?:string

}


export function isRiskAccepted(
 value:RiskAcceptance,
){

 return value.approved

}
