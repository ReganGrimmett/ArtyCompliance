export type ImpactObjectType =
"Assessment"
|
"Document"
|
"Evidence"
|
"Artifact"
|
"SSP"
|
"Finding"
|
"POAM"


export interface ImpactedObject {

id:string

type:ImpactObjectType

relationship:string

}


export interface ImpactPropagationResult {

sourceId:string

impactedObjects:ImpactedObject[]

}


export function hasImpact(
result:ImpactPropagationResult
){

return (
result.impactedObjects.length > 0
)

}
