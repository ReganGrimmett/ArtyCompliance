export interface SSPVersionValidation {

currentVersion:number

snapshotVersion:number

immutable:boolean

}


export function isValidSSPSnapshot(
validation:SSPVersionValidation
){

return (
validation.currentVersion ===
validation.snapshotVersion &&
validation.immutable
)

}
