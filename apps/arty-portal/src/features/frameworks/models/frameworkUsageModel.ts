export type FrameworkUsageType =
"Assessment"
|
"Artifact"
|
"Document"
|
"SSP"


export interface FrameworkUsage {

frameworkId:string

targetId:string

usageType:FrameworkUsageType

}


export function isFrameworkInUse(
usage:FrameworkUsage
){

return Boolean(
usage.targetId
)

}
