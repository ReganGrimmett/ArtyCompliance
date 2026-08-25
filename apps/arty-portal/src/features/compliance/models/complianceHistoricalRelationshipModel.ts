export interface HistoricalRelationshipSnapshot {

relationshipId:string

sourceId:string

targetId:string

capturedAt:string

version:number

immutable:boolean

}


export function isHistoricalSnapshotImmutable(
snapshot:HistoricalRelationshipSnapshot
){

return snapshot.immutable

}
