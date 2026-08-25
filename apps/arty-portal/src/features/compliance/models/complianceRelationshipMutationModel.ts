export interface RelationshipMutationRequest {

tenantId:string

sourceId:string

targetId:string

relationship:string

}


export interface RelationshipMutationResult {

created:boolean

}


export function relationshipCreated(
result:RelationshipMutationResult
){

return result.created

}
