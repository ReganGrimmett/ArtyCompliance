export interface FrameworkVersion {

frameworkId:string

version:number

createdBy:string

createdAt:string

immutable:boolean

}


export function isFrameworkVersionImmutable(
version:FrameworkVersion
){

return version.immutable

}
