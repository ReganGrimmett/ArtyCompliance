export interface ComplianceNavigationContext {

sourceId:string

sourceType:string

targetId:string

targetType:string

}


export function canNavigateRelationship(
context:ComplianceNavigationContext
){

return Boolean(
context.sourceId &&
context.targetId
)

}
