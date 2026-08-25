export interface RelationshipValidation {

sourceExists:boolean

targetExists:boolean

tenantMatches:boolean

}


export function isRelationshipValid(
validation:RelationshipValidation
){

return (
validation.sourceExists &&
validation.targetExists &&
validation.tenantMatches
)

}
