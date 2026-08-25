export type FrameworkVersionState =
| "Draft"
| "Review"
| "Published"
| "Deprecated"
| "Archived"


export interface FrameworkVersion {

version:string

state:FrameworkVersionState

}


export function isPublished(
version:FrameworkVersion
){

return version.state === "Published"

}
