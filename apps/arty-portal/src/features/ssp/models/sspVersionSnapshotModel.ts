export interface SSPVersionSnapshot {

sspId:string

version:number

createdBy:string

createdAt:string

immutable:boolean

sectionCount:number

}


export function isImmutableSSPVersion(
snapshot:SSPVersionSnapshot
){

return snapshot.immutable

}
