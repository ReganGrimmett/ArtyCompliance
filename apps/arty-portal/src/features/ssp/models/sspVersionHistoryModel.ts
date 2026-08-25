export interface SSPVersion {

version:string

author:string

timestamp:string

}


export function hasVersionHistory(
versions:SSPVersion[]
){

return versions.length > 0

}
