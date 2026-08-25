export type FrameworkVersionStatus =
| "Draft"
| "Review"
| "Published"
| "Deprecated"
| "Archived"


export interface FrameworkVersion {

version:string

status:FrameworkVersionStatus

}


export function isPublished(
version:FrameworkVersion
){

return version.status === "Published"

}
