export interface HistoricalComplianceSnapshot {

snapshotId:string

objectCount:number

relationshipCount:number

immutable:boolean

}


export function canReconstructComplianceState(
snapshot:HistoricalComplianceSnapshot
){

return (
snapshot.objectCount > 0 &&
snapshot.relationshipCount > 0 &&
snapshot.immutable
)

}
