export interface SSPVersion {

version:string

content:string

author:string

}


export interface SSPComparison {

different:boolean

}


export function compareSSPVersions(
oldVersion:SSPVersion,
newVersion:SSPVersion
){

return {
different:
oldVersion.content !== newVersion.content
}

}
