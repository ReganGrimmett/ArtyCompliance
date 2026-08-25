export interface RelationshipIntegrityCheck {

sourceExists:boolean

targetExists:boolean

relationshipValid:boolean

}


export function isRelationshipIntegrityValid(
check:RelationshipIntegrityCheck
){

return (
check.sourceExists &&
check.targetExists &&
check.relationshipValid
)

}
